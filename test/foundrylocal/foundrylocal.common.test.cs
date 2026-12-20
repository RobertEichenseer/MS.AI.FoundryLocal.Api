namespace foundrylocal;

using System.Text;
using MS.AI.FoundryLocal.API;

public class LocalInferenceTest
{
    private LocalInference _localInference;
    private string _modelPath = "C:\\ModelCache\\FoundryLocal";
    private string _modelAlias = "qwen3.5-9b"; 
    private string _appName = "LocalInferenceTestApp";

    public LocalInferenceTest()
    {
        _localInference = new LocalInference(_appName, _modelPath, _modelAlias);
    }

    [Fact]
    public async Task RunAsync_Dev()
    {
        string prompt = "Explain the Super Bowl in 3 sentences.";

        bool registrationResult = await _localInference.RegisterExecutionProviders();
        bool modelLoadResult = await _localInference.DownloadAndLoadModel();

        StringBuilder stringBuilder = new StringBuilder();
        await foreach (string result in _localInference.ProcessStreamingRequest(prompt))
        {
            stringBuilder.Append(result);
        }

        Console.WriteLine(stringBuilder.ToString());
        Assert.False(string.IsNullOrWhiteSpace(stringBuilder.ToString()));

        await _localInference.UnloadModel();
    }
}
