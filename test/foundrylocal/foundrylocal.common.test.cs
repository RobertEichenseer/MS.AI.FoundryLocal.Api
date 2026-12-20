namespace foundrylocal;

using System.Text;
using Microsoft.AI.Foundry.Local;
using MS.AI.FoundryLocal.API;

public class LocalInferenceTest
{
    private string _modelPath = "C:\\ModelCache\\FoundryLocal";
    private string _modelAlias = "qwen3.5-9b"; 
    private string _appName = "LocalInferenceTestApp";
    IModel? model = null;


    [Fact]
    public async Task ProcessStreamingRequest_Dev()
    {
        LocalInference localInference = await LocalInference.CreateAsync(_appName, _modelPath);
        FoundryManagement catalogManagement = await FoundryManagement.CreateAsync(_appName, _modelPath);

        bool registrationResult = await catalogManagement.RegisterDownloadExecutionProviders();
        model = await catalogManagement.DownloadAndLoadModel(_modelAlias);

        string prompt = "Explain the Super Bowl in 3 sentences.";
        StringBuilder stringBuilder = new StringBuilder();
        await foreach (string result in localInference.ProcessStreamingRequest(prompt, model))
        {
            stringBuilder.Append(result);
        }

        await catalogManagement.UnloadModel(model); 
        
        Console.WriteLine(stringBuilder.ToString());
        Assert.False(string.IsNullOrWhiteSpace(stringBuilder.ToString()));

    }
}
