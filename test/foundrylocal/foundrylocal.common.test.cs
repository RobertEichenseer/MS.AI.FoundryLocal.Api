namespace foundrylocal;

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
        bool receivedResponse = false;
        string prompt = "Explain the Super Bowl in 3 sentences.";

        await foreach (string result in _localInference.RunAsync(prompt))
        {
            Console.WriteLine(result);
            receivedResponse = true;
        }

        Assert.True(receivedResponse);
    }
}
