namespace Gooey.Ai.OpenRouter;

/// <summary>Which hosts OpenRouter may use for a request.</summary>
public sealed record OpenRouterRouting
{
    /// <summary>Gets or sets the hosts to try first, in order, for example <c>anthropic</c>. The default is <see langword="null"/>.</summary>
    public IReadOnlyList<string>? Order { get; init; }

    /// <summary>Gets or sets the only hosts that may be used. The default is <see langword="null"/>, which allows all.</summary>
    public IReadOnlyList<string>? Only { get; init; }

    /// <summary>Gets or sets the hosts that must not be used. The default is <see langword="null"/>.</summary>
    public IReadOnlyList<string>? Ignore { get; init; }

    /// <summary>Gets or sets whether OpenRouter may use another host when the first fails. The default is <see langword="null"/>, which lets OpenRouter allow it.</summary>
    public bool? AllowFallbacks { get; init; }

    /// <summary>Gets or sets whether OpenRouter may only use hosts that support every parameter of the request. The default is <see langword="null"/>.</summary>
    public bool? RequireParameters { get; init; }

    /// <summary>Gets or sets whether OpenRouter may only use hosts that keep no copy of the data. The default is <see langword="null"/>.</summary>
    public bool? ZeroDataRetention { get; init; }

    /// <summary>Gets or sets what OpenRouter prefers when it picks a host. The default is <see langword="null"/>, which lets OpenRouter balance price, speed and reliability.</summary>
    public OpenRouterSort? Sort { get; init; }
}
