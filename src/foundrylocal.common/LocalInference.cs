namespace MS.AI.FoundryLocal.API;
using System.Collections.Generic;
using Microsoft.AI.Foundry.Local;
using Microsoft.Extensions.Logging.Abstractions;

public class LocalInference
{
    private string _appName;
    private string _modelPath;
    private string _modelAlias;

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
                ModelCacheDir = $"{_modelPath}\\models"
            },
            NullLogger.Instance
        ).Wait(); 
        _foundryLocalManager = FoundryLocalManager.Instance;

    }

    public async IAsyncEnumerable<string> RunAsync(string prompt)
    {
        
        CancellationToken cancellationToken = new CancellationToken();

        // Discover execution providers and register any that are not already registered.
        EpInfo[] ePInfo = _foundryLocalManager.DiscoverEps();
        string[] unregisteredEps = [.. ePInfo
            .Where(ep => !ep.IsRegistered)
            .Select(ep => ep.Name)];

        if (unregisteredEps.Length == 0)
        {
            Console.WriteLine("All execution providers are registered.");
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
        }

        

        // <model_setup>
        // Get the model catalog
        ICatalog catalog = await _foundryLocalManager.GetCatalogAsync();


        // Get a model using an alias.
        IModel model = await catalog.GetModelAsync(_modelAlias) ?? throw new Exception("Model not found");

        // Download the model (the method skips download if already cached)
        await model.DownloadAsync(progress =>
        {
            Console.Write($"\rDownloading model: {progress:F2}%");
            if (progress >= 100f)
            {
                Console.WriteLine();
            }
        });

        // Load the model
        Console.Write($"Loading model {model.Id}...");
        await model.LoadAsync();
        Console.WriteLine("done.");
        // </model_setup>

        try
        {
            // <chat_completion>
            // Create a stateful native chat session and enable streaming.
            using ChatSession chatSession = new ChatSession(model);
            chatSession.SetStreaming(true);
            using Request request = new Request();
            request.AddItem(MessageItem.User(prompt));

            // Get a streaming chat completion response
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
            // </chat_completion>
        }
        finally
        {
            await model.UnloadAsync();
        }
    }
}
