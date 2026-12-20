namespace MS.AI.FoundryLocal.API;
using System.Collections.Generic;
using global::FoundryLocal.Common;
using Microsoft.AI.Foundry.Local;

public class LocalInference
{

    private readonly FoundryLocalManager _foundryLocalManager;

    private LocalInference(FoundryLocalManager foundryLocalManager)
    {
        _foundryLocalManager = foundryLocalManager;
    }

    public static async Task<LocalInference> CreateAsync(string appName, string modelPath)
    {
        FoundryLocalManager foundryLocalManager = await FoundryLocalManagerFactory.GetOrCreateAsync(appName, modelPath);
        return new LocalInference(foundryLocalManager);
    }

    public async IAsyncEnumerable<string> ProcessStreamingRequest(string prompt, IModel model)
    {
        CancellationToken cancellationToken = new CancellationToken();
        
        using ChatSession chatSession = new ChatSession(model);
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
