namespace foundrylocal;

using System.Text;
using Microsoft.AI.Foundry.Local;
using MS.AI.FoundryLocal.API;

public class FoundryManagementTest
{
    private string _modelPath = "C:\\ModelCache\\FoundryLocal";
    private string _modelAlias = "qwen3.5-9b"; 
    private string _appName = "LocalInferenceTestApp";

    [Fact]
    public async Task ListAvailableModels_Dev()
    {
        FoundryManagement catalogManagement = await FoundryManagement.CreateAsync(_appName, _modelPath);
        string modelInfo = await catalogManagement.ListAvailableModels();
        Console.WriteLine(modelInfo);

        string detailedModelInfo = await catalogManagement.ListAvailableModels(detailed: true);
        Console.WriteLine(detailedModelInfo);

        Assert.NotEmpty(modelInfo);
    }

    [Fact]
    public async Task GetCachedModels_Dev()
    {
        FoundryManagement catalogManagement = await FoundryManagement.CreateAsync(_appName, _modelPath);
        string modelInfo = await catalogManagement.GetCachedModels();
        Console.WriteLine(modelInfo);

        string detailedModelInfo = await catalogManagement.GetCachedModels(detailed: true);
        Console.WriteLine(detailedModelInfo);

        Assert.NotEmpty(modelInfo);
    }

    [Fact]
    public async Task DownloadAndLoadModel_Dev()
    {
        FoundryManagement catalogManagement = await FoundryManagement.CreateAsync(_appName, _modelPath);
        await catalogManagement.RegisterDownloadExecutionProviders();
        IModel model = await catalogManagement.DownloadAndLoadModel(_modelAlias);
        Assert.NotNull(model);
        bool success = await catalogManagement.UnloadModel(model);

    }

    [Fact]
    public async Task DiscoverExecutionProviders_Dev()
    {
        FoundryManagement catalogManagement = await FoundryManagement.CreateAsync(_appName, _modelPath);
        string executionProviders = await catalogManagement.DiscoverExecutionProviders();
        Console.WriteLine(executionProviders);
        
        Assert.NotEmpty(executionProviders);
    }


}
