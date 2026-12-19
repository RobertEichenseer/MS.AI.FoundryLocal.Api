namespace MS.AI.FoundryLocal.API;
using System.Threading.Tasks;
using Microsoft.AI.Foundry.Local;

public class LocalInference
{
    private string _appName;

    public LocalInference(string appName)
    {
        _appName = appName;
    }

    public async Task<string> RunAsync(string prompt)
    {
        
        CancellationToken cancellationToken = new CancellationToken();

        string userProfilePath = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        Configuration configuration = new Configuration
        {
            AppName = _appName,
            ModelCacheDir = $"{userProfilePath}\\.foundry\\cache\\models",
            LogLevel = Microsoft.AI.Foundry.Local.LogLevel.Information
        };


        // Initialize the singleton instance.
        await FoundryLocalManager.CreateAsync(configuration, Utils.GetAppLogger());
        FoundryLocalManager foundryLocalManager = FoundryLocalManager.Instance;


        // Discover available execution providers and their registration status.
        EpInfo[] ePInfo = foundryLocalManager.DiscoverEps();
        int maxNameLen = 30;
        Console.WriteLine("Available execution providers:");
        Console.WriteLine($"  {"Name".PadRight(maxNameLen)}  Registered");
        Console.WriteLine($"  {new string('─', maxNameLen)}  {"──────────"}");
        foreach (EpInfo epInfo in ePInfo)
        {
            Console.WriteLine($"  {epInfo.Name.PadRight(maxNameLen)}  {epInfo.IsRegistered}");
        }

        // Download and register all execution providers with per-EP progress.
        // EP packages include dependencies and may be large.
        // Download is only required again if a new version of the EP is released.
        // For cross platform builds there is no dynamic EP download and this will return immediately.
        Console.WriteLine("\nDownloading execution providers:");
        if (ePInfo.Length > 0)
        {
            string currentEp = "";
            await foundryLocalManager.DownloadAndRegisterEpsAsync((epName, percent) =>
            {
                if (epName != currentEp)
                {
                    if (currentEp != "")
                    {
                        Console.WriteLine();
                    }
                    currentEp = epName;
                }
                Console.Write($"\r  {epName.PadRight(maxNameLen)}  {percent,6:F1}%");
            });
            Console.WriteLine();
        }
        else
        {
            Console.WriteLine("No execution providers to download.");
        }
        // </init>

        // <model_setup>
        // Get the model catalog
        ICatalog catalog = await foundryLocalManager.GetCatalogAsync();


        // Get a model using an alias.
        IModel model = await catalog.GetModelAsync("phi-4") ?? throw new Exception("Model not found");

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

        // <chat_completion>
        // Create a stateful native chat session and enable streaming.
        using ChatSession chatSession = new ChatSession(model);
        chatSession.SetStreaming(true);
        using Request request = new Request();
        request.AddItem(MessageItem.User("Why is the sky blue?"));

        // Get a streaming chat completion response
        Console.WriteLine("Chat completion response:");
        await using StreamingResponse streamingResponse = chatSession.ProcessStreamingRequestAsync(request, cancellationToken);
        await foreach (var response in streamingResponse)
        {
            using (response)
            {
                if (response is TextItem { Type: TextItemType.Default } text)
                {
                    Console.Write(text.Text);
                    Console.Out.Flush();
                }
            }
        }
        using Response finalResponse = await streamingResponse.FinalResponse;
        Console.WriteLine();
        // </chat_completion>

        // <cleanup>
        // Tidy up - unload the model
        finalResponse.Dispose();
        await streamingResponse.DisposeAsync();
        request.Dispose();
        chatSession.Dispose();
        await model.UnloadAsync();
        // </cleanup>
        // </complete_code>

        
        
        
        // Implement the asynchronous run logic here
        await Task.Delay(0); // Simulate asynchronous work
        return $"Running {_appName} with prompt: {prompt}";
    }
}
