namespace MS.AI.FoundryLocal.API;

using System.Threading.Channels;
using global::FoundryLocal.Common;
using Microsoft.AI.Foundry.Local;
using NAudio.Wave;

public class LocalTranscription
{
    private readonly FoundryLocalManager _foundryLocalManager;

    private LocalTranscription(FoundryLocalManager foundryLocalManager)
    {
        _foundryLocalManager = foundryLocalManager;
    }

    public static async Task<LocalTranscription> CreateAsync(string appName, string modelPath)
    {
        FoundryLocalManager foundryLocalManager = await FoundryLocalManagerFactory.GetOrCreateAsync(appName, modelPath);
        return new LocalTranscription(foundryLocalManager);
    }

    public async Task<string> TranscribeStreamingAudioAsync(
        string modelAlias,
        CancellationToken cancellationToken,
        Action<string>? onPartialTranscript = null,
        Action? onListeningStarted = null)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            throw new PlatformNotSupportedException("Live microphone transcription currently requires Windows.");
        }

        await _foundryLocalManager.DownloadAndRegisterEpsAsync().ConfigureAwait(false);

        ICatalog catalog = await _foundryLocalManager.GetCatalogAsync();
        IModel model = await catalog.GetModelAsync(modelAlias) ?? throw new InvalidOperationException($"The transcription model '{modelAlias}' was not found.");

        if (!await model.IsCachedAsync())
        {
            await model.DownloadAsync();
        }

        await model.LoadAsync();

        try
        {
            using AudioSession audioSession = new AudioSession(model);
            audioSession.SetStreaming(true);
            audioSession.SetOptions(new RequestOptions
            {
                AdditionalOptions = new Dictionary<string, string>(),
            });

            using ItemQueue audioQueue = new ItemQueue();
            using Request request = new Request();
            request.AddItem(AudioItem.CreateFormatDescriptor("pcm", sampleRate: 16000, channels: 1));
            request.AddItem(audioQueue, takeOwnership: false);

            Channel<byte[]> capturedAudio = Channel.CreateBounded<byte[]>(
                new BoundedChannelOptions(50)
                {
                    SingleReader = true,
                    SingleWriter = true,
                    FullMode = BoundedChannelFullMode.DropOldest,
                });

            Task forwardAudioTask = Task.Run(async () =>
            {
                try
                {
                    await foreach (byte[] byteChunk in capturedAudio.Reader.ReadAllAsync().ConfigureAwait(false))
                    {
                        audioQueue.Push(BytesItem.CreateOwned(byteChunk));
                    }
                }
                finally
                {
                    audioQueue.MarkFinished();
                }
            });

            StreamingResponse streamingResponse = audioSession.ProcessStreamingRequestAsync(request);
            await using (streamingResponse)
            {
                Task transcriptionTask = Task.Run(async () =>
                {
                    await foreach (Item item in streamingResponse.ConfigureAwait(false))
                    {
                        using (item)
                        {
                            if (item is SpeechSegmentItem speechSegmentItem)
                            {
                                onPartialTranscript?.Invoke(speechSegmentItem.Text);
                            }
                        }
                    }
                });

                try
                {
                    using WaveIn waveIn = new WaveIn
                    {
                        WaveFormat = new WaveFormat(rate: 16000, bits: 16, channels: 1),
                        BufferMilliseconds = 100,
                    };

                    waveIn.DataAvailable += (_, eventArgs) =>
                    {
                        if (eventArgs.BytesRecorded == 0)
                        {
                            return;
                        }

                        byte[] chunk = new byte[eventArgs.BytesRecorded];
                        Buffer.BlockCopy(eventArgs.Buffer, 0, chunk, 0, chunk.Length);
                        capturedAudio.Writer.TryWrite(chunk);
                    };

                    bool recordingStarted = false;
                    try
                    {
                        waveIn.StartRecording();
                        recordingStarted = true;
                        onListeningStarted?.Invoke();
                        await Task.WhenAny(
                            Task.Delay(Timeout.Infinite, cancellationToken),
                            transcriptionTask).ConfigureAwait(false);
                        if (transcriptionTask.IsCompleted)
                        {
                            await transcriptionTask.ConfigureAwait(false);
                        }
                    }
                    finally
                    {
                        if (recordingStarted)
                        {
                            waveIn.StopRecording();
                        }
                    }
                }
                finally
                {
                    capturedAudio.Writer.TryComplete();
                    await Task.WhenAll(forwardAudioTask, transcriptionTask).ConfigureAwait(false);
                }

                using var finalResponse = await streamingResponse.FinalResponse.ConfigureAwait(false);
                foreach (var item in finalResponse)
                {
                    using (item)
                    {
                        if (item is SpeechResultItem result)
                        {
                            return result.Text;
                        }
                    }
                }

                return string.Empty;
            }
        }
        finally
        {
            await model.UnloadAsync().ConfigureAwait(false);
        }
    }
}
