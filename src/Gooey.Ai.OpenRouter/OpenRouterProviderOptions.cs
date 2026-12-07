namespace Gooey.Ai.OpenRouter;

/// <summary>The settings of an <see cref="OpenRouterProvider"/>.</summary>
public sealed record OpenRouterProviderOptions
{
    /// <summary>Gets or sets the address of the API, which ends in a slash. The default is <c>https://openrouter.ai/api/v1/</c>.</summary>
    public Uri BaseAddress { get; init; } = new("https://openrouter.ai/api/v1/");

    /// <summary>Gets or sets the address of the app, which OpenRouter shows as the source of the requests. The default is <see langword="null"/>.</summary>
    public Uri? AppAddress { get; init; }

    /// <summary>Gets or sets the name of the app, which OpenRouter shows as the source of the requests. The default is <see langword="null"/>.</summary>
    public string? AppName { get; init; }

    /// <summary>Gets or sets how long the list of models is kept before it is read again. <see cref="TimeSpan.Zero"/> reads it on every call. The default is one hour.</summary>
    public TimeSpan ModelCacheDuration { get; init; } = TimeSpan.FromHours(1);
}
