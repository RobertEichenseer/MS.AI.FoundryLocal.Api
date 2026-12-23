using MS.AI.FoundryLocal.API;

const string modelPath = "C:\\ModelCache\\FoundryLocal";
const string modelAlias = "nemotron-speech-streaming-en-0.6b";
const string appName = "LocalInferenceTestApp";

if (!OperatingSystem.IsWindows())
{
    Console.Error.WriteLine("Live microphone transcription currently requires Windows.");
    return;
}

LocalTranscription localTranscription = await LocalTranscription.CreateAsync(appName, modelPath);
CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
TaskCompletionSource listeningStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

Task<string> transcriptionTask = localTranscription.TranscribeStreamingAudioAsync(
    modelAlias,
    cancellationTokenSource.Token,
    partialTranscript =>
    {
        Console.Write(partialTranscript);
        Console.Out.Flush();
    },
    () =>
    {
        Console.WriteLine("Listening. Speak into your microphone, then press Enter to stop.");
        listeningStarted.TrySetResult();
    });

if (await Task.WhenAny(listeningStarted.Task, transcriptionTask) == transcriptionTask)
{
    await transcriptionTask;
}

await Console.In.ReadLineAsync();
cancellationTokenSource.Cancel();

string transcript = await transcriptionTask;
Console.WriteLine();
Console.WriteLine(string.IsNullOrWhiteSpace(transcript)
    ? "No speech was transcribed."
    : $"Final transcript: {transcript}");