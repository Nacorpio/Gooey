using Gooey.Ai;
using Gooey.Ai.OpenRouter;

namespace Gooey.Ai.Smoke;

/// <summary>The NativeAOT smoke app of the AI packages, which CI publishes to prove they stay trim- and AOT-clean.</summary>
/// <remarks>
/// <para>The app sends one chat request, once complete and once streamed, through OpenRouter when the <c>OPENROUTER_API_KEY</c> environment variable is set, and prints the reply with its token usage and cost. Without a key it exits successfully after it has built a request, so CI needs no secret.</para>
/// </remarks>
public static class Program
{
    /// <summary>The name of the environment variable that holds the key.</summary>
    private const string KeyVariable = "OPENROUTER_API_KEY";

    /// <summary>Runs the app.</summary>
    /// <returns>0 when the app succeeded, and 1 when the request failed.</returns>
    public static async Task<int> Main()
    {
        var credentials = new EnvironmentCredentialSource(new Dictionary<string, string> { [OpenRouterProvider.ProviderId] = KeyVariable });
        var registry = new AiProviderRegistry();
        registry.Register(new OpenRouterProvider(new HttpClient(), credentials));

        var chat = registry.Get<IAiChatProvider>(OpenRouterProvider.ProviderId);
        var request = new AiChatRequest("openai/gpt-4o-mini", [AiChatMessage.User("Say hello in five words.")])
        {
            MaxTokens = 30,
            Options = [new OpenRouterOptions { Routing = new() { Sort = OpenRouterSort.Price } }],
        };

        if (await credentials.GetKeyAsync(chat.Id) is null)
        {
            Console.WriteLine($"No {KeyVariable}: skipped the request.");
            return 0;
        }

        try
        {
            var response = await chat.CompleteAsync(request);
            Console.WriteLine($"{response.Text} ({response.Usage.InputTokens} in, {response.Usage.OutputTokens} out, cost {response.Usage.Cost})");

            await foreach (var item in registry.Get<IAiStreamingProvider>(OpenRouterProvider.ProviderId).StreamAsync(request))
            {
                switch (item)
                {
                    case AiTextDelta text: Console.Write(text.Text.Span); break;
                    case AiUsage usage: Console.WriteLine($" ({usage.TotalTokens} tokens)"); break;
                    case AiFailed failed: Console.WriteLine($"Failed: {failed.Error.Message}"); return 1;
                    case AiReasoningDelta or AiToolCallDelta or AiCompleted or null: break;
                }
            }

            return 0;
        }
        catch (AiException exception)
        {
            Console.WriteLine($"Failed: {exception.Error.Kind}: {exception.Error.Message}");
            return 1;
        }
    }
}
