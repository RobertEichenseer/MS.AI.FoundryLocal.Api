namespace foundrylocal;

using System.Text;
using Microsoft.AI.Foundry.Local;
using MS.AI.FoundryLocal.API;

public class FoundryLocalTranscriptionTest
{
    private string _modelPath = "C:\\ModelCache\\FoundryLocal";
    private string _modelAlias = "nemotron-speech-streaming-en-0.6b"; 
    private string _appName = "LocalInferenceTestApp";
    private IModel? _model = null;
    LocalTranscription? _localTranscription = null;


    [Fact]
    public async Task ProcessStreamingRequest_Dev()
    {
        _localTranscription = await LocalTranscription.CreateAsync(_appName, _modelPath);
            FoundryManagement catalogManagement = await FoundryManagement.CreateAsync(_appName, _modelPath);

        bool registrationResult = await catalogManagement.RegisterDownloadExecutionProviders();
        _model = await catalogManagement.DownloadAndLoadModel(_modelAlias);

        await _localTranscription.TranscribeStreamingAudioAsync();

        
        Assert.True(true);

    }

    

}
