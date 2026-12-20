namespace foundrylocal;

using System.Text;
using MS.AI.FoundryLocal.API;

public class LocalInferenceTest
{
    private LocalInference _localInference;
    private CatalogManagement _catalogManagement;
    private string _modelPath = "C:\\ModelCache\\FoundryLocal";
    private string _modelAlias = "qwen3.5-9b"; 
    private string _appName = "LocalInferenceTestApp";

    public LocalInferenceTest()
    {
        _localInference = new LocalInference(_appName, _modelPath, _modelAlias);
        _catalogManagement = new CatalogManagement(_appName, _modelPath);
    }

    [Fact]
    public async Task ProcessStreamingRequest_Dev()
    {
        string prompt = "Explain the Super Bowl in 3 sentences.";

        //bool registrationResult = await _localInference.RegisterExecutionProviders();
        //bool modelLoadResult = await _localInference.DownloadAndLoadModel();
        bool registrationResult = await _catalogManagement.RegisterDownloadExecutionProviders();
        bool modelLoadResult = await _catalogManagement.DownloadAndLoadModel(_modelAlias) != null;

        StringBuilder stringBuilder = new StringBuilder();
        await foreach (string result in _localInference.ProcessStreamingRequest(prompt))
        {
            stringBuilder.Append(result);
        }

        await _localInference.UnloadModel();
        
        Console.WriteLine(stringBuilder.ToString());
        Assert.False(string.IsNullOrWhiteSpace(stringBuilder.ToString()));

    }
}
