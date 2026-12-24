namespace Gooey;

/// <summary>Holds every Density an app, Extension or Theme registered, next to the built-in compact, normal and roomy.</summary>
/// <remarks>
/// <para>
/// A registry belongs to a <see cref="TokenRegistry"/>, because a Density names Tokens. Registering a Density makes it
/// available wherever a built-in one is: <see cref="Theme.Get{T}(Token{T}, ThemeVariant, Density)"/> resolves it for
/// every Theme, including a Theme made before it was registered.
/// </para>
/// <para>
/// Registering never throws for a bad definition. The problems are returned by name, and an invalid Density falls
/// back to its base, or to normal when its base is missing or loops back. Registering a name twice, or a built-in
/// name, is a problem too, and the first registration stays.
/// </para>
/// <para>
/// Reading allocates nothing, and registering is safe from any thread.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registration = tokens.Densities.Register(new DensityDefinition("presentation", "Presentation")
/// {
///     BasedOn = Density.Roomy,
///     Scale = 1.5f,
/// });
///
/// foreach (var message in registration.Messages)
///     Console.WriteLine(message);
/// </code>
/// </example>
public sealed class DensityRegistry
{
    /// <summary>The most bases a Density is followed through, which stops a chain that was never checked.</summary>
    internal const int MaximumDepth = 32;

    /// <summary>Guards registering.</summary>
    private readonly Lock _gate = new();

    /// <summary>The Tokens the Densities name.</summary>
    private readonly TokenRegistry _tokens;

    /// <summary>The registered Densities in the order they were registered. The array is replaced, never changed.</summary>
    private volatile RegisteredDensity[] _entries = [];

    /// <summary>Creates a registry that holds only the built-in Densities.</summary>
    /// <param name="tokens">The registry of the Tokens the Densities name.</param>
    internal DensityRegistry(TokenRegistry tokens) => _tokens = tokens;

    /// <summary>Gets the built-in Densities, then the registered ones in the order they were registered.</summary>
    public IReadOnlyList<Density> All
    {
        get
        {
            var entries = _entries;
            var all = new Density[entries.Length + 3];
            all[0] = Density.Compact;
            all[1] = Density.Normal;
            all[2] = Density.Roomy;
            for (var i = 0; i < entries.Length; i++)
                all[i + 3] = entries[i].Density;

            return all;
        }
    }

    /// <summary>Finds whether a Density is built in or registered.</summary>
    /// <param name="density">The Density.</param>
    /// <returns><see langword="true"/> when the registry knows the Density.</returns>
    public bool Contains(Density density) => IsBuiltIn(density) || Find(density) is not null;

    /// <summary>Gets the name of a Density that is shown to the user.</summary>
    /// <param name="density">The Density.</param>
    /// <returns>The display name, or the name of the Density when the registry does not know it.</returns>
    public string GetDisplayName(Density density)
    {
        if (Find(density) is { } entry)
            return entry.DisplayName;

        if (density == Density.Compact)
            return "Compact";

        if (density == Density.Normal)
            return "Normal";

        return density == Density.Roomy ? "Roomy" : density.Name;
    }

    /// <summary>Registers a Density.</summary>
    /// <param name="definition">The Density as data.</param>
    /// <returns>The Density, and what is wrong with the definition. An invalid Density is still registered, and resolves as its base.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="definition"/> is <see langword="null"/>.</exception>
    public DensityRegistration Register(DensityDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var density = new Density(definition.Name);
        lock (_gate)
        {
            if (IsBuiltIn(density) || Find(density) is not null)
                return new(density, false, [$"The Density '{definition.Name}' is already registered, so the new definition is ignored."]);

            var messages = new List<string>();
            var scale = definition.Scale ?? 1f;
            var indexes = new List<int>();
            var values = new List<object>();
            Validate(definition, messages, indexes, values);
            var basedOn = definition.BasedOn;
            var loops = LoopsBack(density, basedOn);
            if (loops)
                messages.Add($"The Density '{definition.Name}' is based on '{basedOn.Name}', whose bases lead back to '{definition.Name}', so it resolves as normal.");

            var entry = messages.Count == 0
                ? new RegisteredDensity(density, definition.DisplayName, basedOn, scale, [.. indexes], [.. values])
                : new RegisteredDensity(density, definition.DisplayName, loops ? Density.Normal : basedOn, 1f, [], []);
            _entries = [.. _entries, entry];

            return new(density, messages.Count == 0, messages);
        }
    }

    /// <summary>Finds a registered Density.</summary>
    /// <param name="density">The Density.</param>
    /// <returns>The registered Density, or <see langword="null"/> for a built-in or an unknown one.</returns>
    internal RegisteredDensity? Find(Density density)
    {
        foreach (var entry in _entries)
        {
            if (entry.Density == density)
                return entry;
        }

        return null;
    }

    /// <summary>Finds whether a Density is one of the three built in.</summary>
    /// <param name="density">The Density.</param>
    /// <returns><see langword="true"/> for compact, normal and roomy.</returns>
    private static bool IsBuiltIn(Density density) => density == Density.Compact || density == Density.Normal || density == Density.Roomy;

    /// <summary>Finds whether the bases of a Density lead back to a Density.</summary>
    /// <param name="density">The Density that is being registered.</param>
    /// <param name="basedOn">The base it asks for.</param>
    /// <returns><see langword="true"/> when following the bases from <paramref name="basedOn"/> reaches <paramref name="density"/>.</returns>
    private bool LoopsBack(Density density, Density basedOn)
    {
        var current = basedOn;
        for (var depth = 0; depth <= MaximumDepth; depth++)
        {
            if (current == density)
                return true;

            if (Find(current) is not { } entry)
                return false;

            current = entry.BasedOn;
        }

        return true;
    }

    /// <summary>Checks a definition and collects the problems and the Token values.</summary>
    /// <param name="definition">The definition.</param>
    /// <param name="messages">Receives one message for each problem.</param>
    /// <param name="indexes">Receives the position of each valid Token.</param>
    /// <param name="values">Receives the value of each valid Token, of the Token's type.</param>
    private void Validate(DensityDefinition definition, List<string> messages, List<int> indexes, List<object> values)
    {
        var name = definition.Name;
        if (!IsValidName(name))
            messages.Add($"The Density '{name}' needs a name of lowercase letters, digits and hyphens.");

        if (string.IsNullOrWhiteSpace(definition.DisplayName))
            messages.Add($"The Density '{name}' needs a display name.");

        if (definition.Scale is { } scale && (!(scale > 0f) || !float.IsFinite(scale)))
            messages.Add($"The scale of the Density '{name}' must be above 0, and is {scale}.");

        foreach (var (tokenName, value) in definition.Overrides)
        {
            var token = FindToken(tokenName);
            if (token < 0)
            {
                messages.Add($"The Density '{name}' sets the Token '{tokenName}', which no Theme declares.");

                continue;
            }

            var declared = _tokens.Tokens[token];
            if (!TryConvert(value, declared.ValueType, out var converted))
            {
                messages.Add($"The Density '{name}' sets the Token '{tokenName}' to '{value}', which is not a {declared.ValueType.Name}.");

                continue;
            }

            if (converted is float number && _tokens.TryGetScaled(token, out var minimum) && minimum >= 0 && number < ((Token<float>)_tokens.Tokens[minimum]).Default)
            {
                messages.Add($"The Density '{name}' sets the Token '{tokenName}' to {number}, below the accessibility minimum {((Token<float>)_tokens.Tokens[minimum]).Default} of the Token '{_tokens.Tokens[minimum].Name}'.");

                continue;
            }

            indexes.Add(token);
            values.Add(converted);
        }
    }

    /// <summary>Finds the position of a Token by name.</summary>
    /// <param name="name">The name of the Token.</param>
    /// <returns>The position, or <c>-1</c> when no Token has the name.</returns>
    private int FindToken(string name)
    {
        var tokens = _tokens.Tokens;
        for (var i = 0; i < tokens.Count; i++)
        {
            if (string.Equals(tokens[i].Name, name, StringComparison.Ordinal))
                return i;
        }

        return -1;
    }

    /// <summary>Converts a value to the type of a Token's value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="type">The type of the Token's value.</param>
    /// <param name="converted">The value as <paramref name="type"/>.</param>
    /// <returns><see langword="true"/> when the value is of the type, or is a number and the type is a floating point number.</returns>
    private static bool TryConvert(object value, Type type, out object converted)
    {
        converted = value;
        if (type.IsInstanceOfType(value))
            return true;

        if (type == typeof(float) && value is int or long or double or decimal or short or byte)
        {
            converted = Convert.ToSingle(value, System.Globalization.CultureInfo.InvariantCulture);

            return true;
        }

        return false;
    }

    /// <summary>Checks that a name is of lowercase letters, digits and hyphens.</summary>
    /// <param name="name">The name.</param>
    /// <returns><see langword="true"/> when the name is not empty and holds only <c>a</c> to <c>z</c>, digits and hyphens.</returns>
    private static bool IsValidName(string name)
    {
        if (name.Length == 0)
            return false;

        foreach (var c in name)
        {
            if (!(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))
                return false;
        }

        return true;
    }
}
