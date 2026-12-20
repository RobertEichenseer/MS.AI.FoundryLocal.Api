namespace MS.AI.FoundryLocal.API;
using System.Collections.Generic;
using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.Logging.Abstractions;

public class LocalInference
{
    private string _appName;
    private string _modelPath;
    private string _modelAlias;
    IModel? _model = null;

    FoundryLocalManager _foundryLocalManager;

    public LocalInference(string appName, string modelPath, string modelAlias)
    {
        _appName = appName;
        _modelPath = modelPath;
        _modelAlias = modelAlias;
        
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
    }

    public async Task<bool> RegisterExecutionProviders()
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

    public async Task<bool> DownloadAndLoadModel()
    {
        ICatalog catalog = await _foundryLocalManager.GetCatalogAsync();
        _model = await catalog.GetModelAsync(_modelAlias) ?? throw new Exception("Model not found");

        await _model.DownloadAsync(progress =>
        {
            Console.WriteLine($"\rDownloading model: {progress:F2}%");
        });

        Console.Write($"Loading model {_model.Id}...");
        await _model.LoadAsync();
        Console.WriteLine("Model loaded");

        return true;
    }

    public async Task<bool> UnloadModel()
    {
        if (_model != null)
        {
            await _model.UnloadAsync();
            _model = null;
            Console.WriteLine("Model unloaded");
        
            return true;
        }
        else
        {
            Console.WriteLine("No model is loaded.");
        
            return false;
        }
    }

    public async IAsyncEnumerable<string> ProcessStreamingRequest(string prompt)
    {
        CancellationToken cancellationToken = new CancellationToken();
        
        if (_model == null)
        {
            await DownloadAndLoadModel();
            if (_model == null)
            {
                throw new Exception("Model could not be loaded.");
            }
        }

        using ChatSession chatSession = new ChatSession(_model);
        chatSession.SetStreaming(true);
        using Request request = new Request();
        request.AddItem(MessageItem.User(prompt));

        await using StreamingResponse streamingResponse = chatSession.ProcessStreamingRequestAsync(request, cancellationToken);
        await foreach (var response in streamingResponse)
        {
            using (response)
            {
                if (response is TextItem { Type: TextItemType.Default } text)
                {
                    yield return text.Text;
                }
            }
        }
        using Response finalResponse = await streamingResponse.FinalResponse;
    }
}
