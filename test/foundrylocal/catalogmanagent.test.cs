namespace foundrylocal;

using System.Text;
using Microsoft.AI.Foundry.Local;
using MS.AI.FoundryLocal.API;

public class CatalogManagementTest
{
    private CatalogManagement _catalogManagement;
    private string _modelPath = "C:\\ModelCache\\FoundryLocal";
    private string _modelAlias = "qwen3.5-9b"; 
    private string _appName = "LocalInferenceTestApp";

    public CatalogManagementTest()
    {
        _catalogManagement = new CatalogManagement(_appName, _modelPath);
    }

    [Fact]
    public async Task ListAvailableModels_Dev()
    {
        string modelInfo = await _catalogManagement.ListAvailableModels();
        Console.WriteLine(modelInfo);

        string detailedModelInfo = await _catalogManagement.ListAvailableModels(detailed: true);
        Console.WriteLine(detailedModelInfo);

        Assert.NotEmpty(modelInfo);
    }

    [Fact]
    public async Task GetCachedModels_Dev()
    {
        string modelInfo = await _catalogManagement.GetCachedModels();
        Console.WriteLine(modelInfo);

        string detailedModelInfo = await _catalogManagement.GetCachedModels(detailed: true);
        Console.WriteLine(detailedModelInfo);

        Assert.NotEmpty(modelInfo);
    }

    [Fact]
    public async Task DownloadAndLoadModel_Dev()
    {
        await _catalogManagement.RegisterDownloadExecutionProviders(); 
        IModel model = await _catalogManagement.DownloadAndLoadModel(_modelAlias);
        Assert.NotNull(model);
        bool success = await _catalogManagement.UnloadModel(model);

    }


}
