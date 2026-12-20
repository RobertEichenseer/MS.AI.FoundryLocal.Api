namespace MS.AI.FoundryLocal.API;
using System.Collections.Generic;
using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.Logging.Abstractions;

public class CatalogManagement
{
    private string _appName;
    private string _modelPath;

    FoundryLocalManager _foundryLocalManager;
    ICatalog _catalog;

    public CatalogManagement(string appName, string modelPath)
    {
        _appName = appName;
        _modelPath = modelPath;
        
        // Initialize the singleton instance.
        FoundryLocalManager.CreateAsync(
            new Configuration
            {
                AppName = _appName,
                ModelCacheDir = $"{_modelPath}\\models", 
                AppDataDir = $"{_modelPath}\\appdata"
            },
            NullLogger.Instance
        ).Wait(); 
        _foundryLocalManager = FoundryLocalManager.Instance;
        _catalog = _foundryLocalManager.GetCatalogAsync().Result;
    }

    public async Task<string> GetCachedModels(bool detailed = false)
    {
        List<IModel> models = await _catalog.GetCachedModelsAsync();

        return FormatModelOutput(models, detailed);
    }

    public async Task<string> ListAvailableModels(bool detailed = false)
    {
        List<IModel> models = await _catalog.ListModelsAsync();

        return FormatModelOutput(models, detailed);
    }

    private static string FormatModelOutput(IEnumerable<IModel> models, bool detailed)
    {
        static string modelDetails(IModel model) =>
            $"{model.Alias}{Environment.NewLine}" +
            $"\tId: {model.Id}{Environment.NewLine}" +
            $"\tInfo: {model.Info}{Environment.NewLine}" +
            $"\tVariants: {string.Join(", ", model.Variants.Select(variant => variant.Id))}";

        IEnumerable<string> modelInfo = detailed
            ? models.Select(modelDetails)
            : models.Select(model => model.Alias);

        return string.Join(Environment.NewLine, modelInfo) + Environment.NewLine;
    }

    public async Task<IModel> DownloadAndLoadModel(string modelAlias)
    {
        ICatalog catalog = await _foundryLocalManager.GetCatalogAsync();
        IModel model = await catalog.GetModelAsync(modelAlias) ?? throw new Exception("Model not found");

        await RegisterDownloadExecutionProviders();

        await model.DownloadAsync(progress =>
        {
            Console.WriteLine($"\rDownloading model: {progress:F2}%");
        });

        Console.Write($"Loading model {model.Id}...");
        await model.LoadAsync();
        Console.WriteLine("Model loaded");

        return model;
    }
    public async Task<bool> UnloadModel(IModel model)
    {
        await model.UnloadAsync();
        Console.WriteLine("Model unloaded");
    
        return true;
    }

    public async Task<bool> RegisterDownloadExecutionProviders()
    {
        EpInfo[] ePInfo = _foundryLocalManager.DiscoverEps();
        string[] unregisteredEps = [.. ePInfo
            .Where(ep => !ep.IsRegistered)
            .Select(ep => ep.Name)];

        if (unregisteredEps.Length == 0)
        {
            Console.WriteLine("All execution providers are registered.");
            return true;
        }
        else
        {
            await _foundryLocalManager.DownloadAndRegisterEpsAsync(
                unregisteredEps,
                (epName, percent) =>
                {
                    Console.Write($"\r  {epName}  {percent,6:F1}%");
                });

            Console.WriteLine("All execution providers are registered.");
            return true;
        }
    }
}
