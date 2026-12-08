using System.Text.Json;

namespace Gooey;

/// <summary>Loads a Theme from a JSON document and checks it (ADR-0014).</summary>
/// <remarks>
/// <para>
/// A Theme file names an optional <c>base</c> Theme, sets Token values in <c>tokens</c> for every Theme Variant, and sets
/// values for one Variant in <c>variants</c>. It loads into the same data as a Theme built in code. <see cref="ThemeSchema"/>
/// makes the schema of such a file.
/// </para>
/// <para>
/// Loading checks the whole document and reports every problem, each with the name of the Token: a Token the registry
/// does not declare, a value of the wrong type, and a text and background pair of the registry (see
/// <see cref="TokenRegistry.RequireContrast"/>) whose WCAG contrast the document brings below its minimum in a Variant.
/// A pair is only judged where the document changes one of its colors, so a problem in the base Theme is not blamed on the file.
/// An invalid document never throws and never takes effect: the result holds the base Theme, and each problem is also sent
/// to <see cref="StyleDiagnostics"/>.
/// </para>
/// <para>
/// Reading is done by hand, without reflection, so it works under NativeAOT. Comments and trailing commas are allowed in the
/// file, since people write Themes by hand.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var loader = new ThemeLoader(registry);
/// var result = loader.Load(File.ReadAllText("forest.theme.json"), name =&gt; themes.GetValueOrDefault(name));
///
/// foreach (var message in result.Messages)
///     Console.WriteLine(message);
///
/// var environment = EnvironmentValues.Empty.WithTheme(result.Theme);
/// </code>
/// </example>
public sealed class ThemeLoader
{
    /// <summary>The Theme Variants that are always checked for contrast, besides those the document names.</summary>
    private static readonly ThemeVariant[] _standardVariants = [ThemeVariant.Light, ThemeVariant.Dark, ThemeVariant.HighContrast];

    /// <summary>The registry whose Tokens a Theme file can set.</summary>
    private readonly TokenRegistry _registry;

    /// <summary>Creates a loader for the Tokens of a registry, with the converters for the built-in types.</summary>
    /// <param name="registry">The registry whose Tokens a Theme file can set.</param>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> is <see langword="null"/>.</exception>
    public ThemeLoader(TokenRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        _registry = registry;
    }

    /// <summary>Gets the converters that read Token values. Add one for a Token of a type Gooey does not read.</summary>
    public ThemeValueConverters Converters { get; } = new();

    /// <summary>Loads a Theme from JSON text.</summary>
    /// <param name="json">The document.</param>
    /// <param name="resolveBase">Finds the Theme that a document names in <c>base</c> by name, or gives <see langword="null"/> for a name it does not know. The default is <see langword="null"/>, which knows no name.</param>
    /// <param name="fallback">The Theme the loaded one inherits from when the document names no base, and the result when the document is invalid. The default is <see langword="null"/>, a Theme that sets no Token.</param>
    /// <returns>The loaded Theme and what was wrong with the document. This never throws for the content of the document.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="json"/> is <see langword="null"/>.</exception>
    public ThemeLoadResult Load(string json, Func<string, Theme?>? resolveBase = null, Theme? fallback = null)
    {
        ArgumentNullException.ThrowIfNull(json);

        var parent = fallback ?? Theme.Create(_registry);
        var messages = new List<string>();

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                messages.Add("The Theme must be a JSON object.");
            else
                return Read(document.RootElement, resolveBase, parent, messages);
        }
        catch (JsonException exception)
        {
            messages.Add($"The Theme is not valid JSON: {exception.Message}");
        }

        return Finish(parent, parent, messages, null);
    }

    /// <summary>Reads the document and builds its Theme.</summary>
    /// <param name="root">The document object.</param>
    /// <param name="resolveBase">Finds a base Theme by name.</param>
    /// <param name="fallback">The Theme to inherit from without a <c>base</c>.</param>
    /// <param name="messages">Collects the problems.</param>
    /// <returns>The result.</returns>
    private ThemeLoadResult Read(JsonElement root, Func<string, Theme?>? resolveBase, Theme fallback, List<string> messages)
    {
        string? name = null;
        var parent = fallback;
        JsonElement tokens = default;
        JsonElement variants = default;

        foreach (var property in root.EnumerateObject())
        {
            switch (property.Name)
            {
                case "name":
                    name = ReadText(property, messages);
                    break;
                case "base":
                    if (ReadText(property, messages) is { } baseName)
                    {
                        if (resolveBase?.Invoke(baseName) is { } found)
                            parent = found;
                        else
                            messages.Add($"The base Theme '{baseName}' is not known.");
                    }

                    break;
                case "tokens":
                    tokens = property.Value;
                    break;
                case "variants":
                    variants = property.Value;
                    break;
                default:
                    messages.Add($"The Theme has an unknown property '{property.Name}'. It can have name, base, tokens and variants.");
                    break;
            }
        }

        var theme = parent.Derive();
        var named = new List<ThemeVariant>();

        if (tokens.ValueKind != JsonValueKind.Undefined)
            theme = ReadTokens(tokens, null, theme, messages);

        if (variants.ValueKind == JsonValueKind.Object)
        {
            foreach (var variant in variants.EnumerateObject())
            {
                if (variant.Name.Length == 0)
                {
                    messages.Add("A Theme Variant needs a name.");
                    continue;
                }

                var themeVariant = new ThemeVariant(variant.Name);
                named.Add(themeVariant);
                theme = ReadTokens(variant.Value, themeVariant, theme, messages);
            }
        }
        else if (variants.ValueKind != JsonValueKind.Undefined)
            messages.Add("'variants' must be an object with one entry for each Theme Variant.");

        CheckContrast(parent, theme, named, messages);

        return Finish(theme, parent, messages, name);
    }

    /// <summary>Reads a property that must hold text.</summary>
    /// <param name="property">The property.</param>
    /// <param name="messages">Collects the problems.</param>
    /// <returns>The text, or <see langword="null"/> when the property holds none.</returns>
    private static string? ReadText(JsonProperty property, List<string> messages)
    {
        if (property.Value.ValueKind == JsonValueKind.String && property.Value.GetString() is { Length: > 0 } text)
            return text;

        messages.Add($"'{property.Name}' must be text.");

        return null;
    }

    /// <summary>Reads the Token values of one object into a Theme.</summary>
    /// <param name="values">The object of Token values.</param>
    /// <param name="variant">The Variant the values are for, or <see langword="null"/> for every Variant.</param>
    /// <param name="theme">The Theme so far.</param>
    /// <param name="messages">Collects the problems.</param>
    /// <returns>The Theme with the values set.</returns>
    private Theme ReadTokens(JsonElement values, ThemeVariant? variant, Theme theme, List<string> messages)
    {
        var where = variant is { } v ? $" in the Theme Variant '{v.Name}'" : "";
        if (values.ValueKind != JsonValueKind.Object)
        {
            messages.Add(variant is { } named ? $"The Theme Variant '{named.Name}' must be an object of Token values." : "'tokens' must be an object of Token values.");

            return theme;
        }

        foreach (var entry in values.EnumerateObject())
        {
            var token = Find(entry.Name);
            if (token is null)
            {
                messages.Add($"The Token '{entry.Name}'{where} is not declared.");
                continue;
            }

            if (!Converters.TryGet(token.ValueType, out var converter))
            {
                messages.Add($"The Token '{token.Name}'{where} is a {token.ValueType.Name}, which no converter reads.");
                continue;
            }

            if (!converter.TryRead(entry.Value, out var value, out var error))
            {
                messages.Add($"The Token '{token.Name}'{where} has an invalid value: {error}");
                continue;
            }

            try
            {
                theme = variant is { } themeVariant ? theme.With(themeVariant, token, value) : theme.With(token, value);
            }
            catch (ArgumentException exception)
            {
                messages.Add($"The Token '{token.Name}'{where} has an invalid value: {exception.Message}");
            }
        }

        return theme;
    }

    /// <summary>Finds a Token by name.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The Token, or <see langword="null"/> when the registry declares none with that name.</returns>
    private IToken? Find(string name)
    {
        foreach (var token in _registry.Tokens)
        {
            if (token.Name == name)
                return token;
        }

        return null;
    }

    /// <summary>Checks the contrast of each pair that the document changes, in each Variant.</summary>
    /// <param name="parent">The Theme the document inherits from.</param>
    /// <param name="theme">The loaded Theme.</param>
    /// <param name="named">The Variants the document names.</param>
    /// <param name="messages">Collects the problems.</param>
    private void CheckContrast(Theme parent, Theme theme, List<ThemeVariant> named, List<string> messages)
    {
        foreach (var pair in _registry.ContrastPairs)
        {
            foreach (var variant in _standardVariants)
                CheckContrast(pair, variant, parent, theme, messages);

            foreach (var variant in named)
            {
                if (Array.IndexOf(_standardVariants, variant) < 0)
                    CheckContrast(pair, variant, parent, theme, messages);
            }
        }
    }

    /// <summary>Checks one pair in one Variant.</summary>
    /// <param name="pair">The pair.</param>
    /// <param name="variant">The Variant.</param>
    /// <param name="parent">The Theme the document inherits from.</param>
    /// <param name="theme">The loaded Theme.</param>
    /// <param name="messages">Collects the problems.</param>
    private static void CheckContrast(ContrastPair pair, ThemeVariant variant, Theme parent, Theme theme, List<string> messages)
    {
        var text = theme.Get(pair.Text, variant);
        var background = theme.Get(pair.Background, variant);
        if (text == parent.Get(pair.Text, variant) && background == parent.Get(pair.Background, variant))
            return;

        var ratio = Contrast.Wcag(text, background).Ratio;
        if (ratio < pair.MinimumRatio)
            messages.Add($"The Token '{pair.Text.Name}' on '{pair.Background.Name}' in the Theme Variant '{variant.Name}' has a contrast of {ratio:F2}:1, below the minimum of {pair.MinimumRatio:F1}:1.");
    }

    /// <summary>Makes the result, and reports each problem.</summary>
    /// <param name="loaded">The Theme the document makes.</param>
    /// <param name="fallback">The Theme to give when the document is invalid.</param>
    /// <param name="messages">The problems.</param>
    /// <param name="name">The name the document gives the Theme.</param>
    /// <returns>The result.</returns>
    private static ThemeLoadResult Finish(Theme loaded, Theme fallback, List<string> messages, string? name)
    {
        foreach (var message in messages)
            StyleDiagnostics.Report(name is null ? message : $"Theme '{name}': {message}");

        return messages.Count == 0 ? new(loaded, true, [], name) : new(fallback, false, messages, name);
    }
}
