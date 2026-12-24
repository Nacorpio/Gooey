using System.Runtime.CompilerServices;

namespace Gooey;

/// <summary>A set of Token values that can inherit from a base Theme and override only some Tokens (ADR-0014).</summary>
/// <remarks>
/// <para>
/// A Theme never changes. <c>With</c> and <see cref="Derive"/> make a new Theme and leave the first as it was,
/// so a Theme can be kept and shared freely.
/// </para>
/// <para>
/// A Theme can set a Token for every Theme Variant, and for one Variant only. A Token that a Theme sets for one Variant
/// reads that value in the Variant. Otherwise it reads the value the Theme sets for every Variant, then what the base
/// Theme gives in that Variant, then the Token's default. A Variant that a Theme does not define reads what its base
/// Theme gives for it.
/// </para>
/// <para>
/// A Theme is resolved once, when it is made: it keeps a flat table with one slot for each Token, for every Variant that
/// it or a base Theme defines, with the values of the base Theme already copied in. Reading a Token is an array read,
/// with no search by name, and allocates nothing (ADR-0005). A Token declared after a Theme was made reads its default
/// from that Theme, and a Theme made later reads what the new Gooey version defines.
/// </para>
/// <para>
/// An app gives a window its Theme and Variant with <see cref="ThemeEnvironment.WithTheme(EnvironmentValues, Theme)"/>. A Component reads Tokens
/// with <see cref="ComponentSetup.Read{T}"/>, or follows them with <see cref="ComponentSetup.Watch{T}"/>.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var registry = new TokenRegistry();
/// var accent = registry.Declare("color.accent", new Color(0.18f, 0.49f, 0.2f), "The color of the one accent.");
/// var radius = registry.Declare("radius.md", 6f, "The corner radius of most Components.");
///
/// var baseTheme = Theme.Create(registry);
/// var rounded = baseTheme.Derive().With(radius, 10f);
///
/// var environment = EnvironmentValues.Empty.With(rounded);
/// </code>
/// </example>
public sealed class Theme
{
    /// <summary>The registry whose Tokens the Theme holds values for.</summary>
    private readonly TokenRegistry _registry;

    /// <summary>The values this Theme sets for every Variant, by the position of the Token, and <see langword="null"/> where it sets none.</summary>
    private readonly object?[] _own;

    /// <summary>The values this Theme sets for one Variant, for each Variant it sets any in.</summary>
    private readonly VariantValues[] _ownVariants;

    /// <summary>The value of every Token when no Variant is asked for, resolved over the base Themes.</summary>
    private readonly object?[] _resolved;

    /// <summary>The value of every Token in each Variant that this Theme or a base Theme defines, resolved over the base Themes.</summary>
    private readonly VariantValues[] _resolvedVariants;

    /// <summary>What this Theme sets for Densities.</summary>
    private readonly DensityRules _density;

    /// <summary>Creates a Theme and resolves it.</summary>
    /// <param name="registry">The registry whose Tokens the Theme holds values for.</param>
    /// <param name="baseTheme">The Theme this one inherits from, or <see langword="null"/>.</param>
    /// <param name="own">The values the Theme sets for every Variant, which the Theme owns.</param>
    /// <param name="ownVariants">The values the Theme sets for one Variant, which the Theme owns.</param>
    /// <param name="density">What the Theme sets for Densities.</param>
    private Theme(TokenRegistry registry, Theme? baseTheme, object?[] own, VariantValues[] ownVariants, DensityRules density)
    {
        _density = density;
        _registry = registry;
        Base = baseTheme;
        _own = own;
        _ownVariants = ownVariants;

        var length = registry.Tokens.Count;
        _resolved = Resolve(length, own, null, baseTheme?._resolved);

        var variants = new List<ThemeVariant>();
        foreach (var variant in ownVariants)
            variants.Add(variant.Variant);

        if (baseTheme is not null)
        {
            foreach (var variant in baseTheme._resolvedVariants)
            {
                if (!variants.Contains(variant.Variant))
                    variants.Add(variant.Variant);
            }
        }

        _resolvedVariants = new VariantValues[variants.Count];
        for (var i = 0; i < variants.Count; i++)
        {
            var variant = variants[i];
            _resolvedVariants[i] = new(variant, Resolve(length, own, Find(ownVariants, variant), baseTheme?.Table(variant)));
        }
    }

    /// <summary>Gets the Theme this one inherits from, or <see langword="null"/> for a Theme that every Token takes its default in.</summary>
    public Theme? Base { get; }

    /// <summary>Creates a Theme that sets no Token, so every Token has its default.</summary>
    /// <param name="registry">The registry whose Tokens the Theme can set.</param>
    /// <returns>The Theme.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="registry"/> is <see langword="null"/>.</exception>
    public static Theme Create(TokenRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        return new(registry, null, [], [], DensityRules.Empty);
    }

    /// <summary>Makes a Theme that inherits from this one and sets no Token itself.</summary>
    /// <returns>The new Theme, whose <see cref="Base"/> is this Theme.</returns>
    public Theme Derive() => new(_registry, this, [], [], DensityRules.Empty);

    /// <summary>Makes a Theme that sets one more Token for every Variant.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value. It replaces the value this Theme had for the Token.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. This Theme does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public Theme With<T>(Token<T> token, T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(value);

        VerifyOwns(token);

        return new(_registry, Base, Set(_own, token.Index, value), _ownVariants, _density);
    }

    /// <summary>Makes a Theme that sets one more Token for one Variant.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="variant">The Variant the value is for.</param>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value. It replaces the value this Theme had for the Token in the Variant.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. This Theme does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public Theme With<T>(ThemeVariant variant, Token<T> token, T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(value);

        VerifyOwns(token);

        return new(_registry, Base, _own, SetVariant(variant, token.Index, value), _density);
    }

    /// <summary>Makes a Theme that sets one more Token for every Variant, from a Token and a value whose types are only known when the program runs, as when a Theme is loaded from a file.</summary>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value, which must be of the Token's <see cref="IToken.ValueType"/>.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. This Theme does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry, or <paramref name="value"/> is not of the type of the Token's value.</exception>
    public Theme With(IToken token, object value) => new(_registry, Base, Set(_own, Check(token, value), value), _ownVariants, _density);

    /// <summary>Makes a Theme that sets one more Token for one Variant, from a Token and a value whose types are only known when the program runs.</summary>
    /// <param name="variant">The Variant the value is for.</param>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value, which must be of the Token's <see cref="IToken.ValueType"/>.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. This Theme does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry, or <paramref name="value"/> is not of the type of the Token's value.</exception>
    public Theme With(ThemeVariant variant, IToken token, object value) => new(_registry, Base, _own, SetVariant(variant, Check(token, value), value), _density);

    /// <summary>Reads the value of a Token in this Theme, when no Variant is asked for.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <returns>The value this Theme or a base Theme sets for every Variant, or the Token's default when none does.</returns>
    /// <remarks>
    /// <para>
    /// Reading allocates nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public T Get<T>(Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        VerifyOwns(token);

        return Read(_resolved, token);
    }

    /// <summary>Reads the value of a Token in this Theme, in a Variant.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <param name="variant">The Variant.</param>
    /// <returns>The value of the Token in the Variant, which is what the Theme or a base Theme sets for the Variant, else for every Variant, else the Token's default.</returns>
    /// <remarks>
    /// <para>
    /// Reading allocates nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public T Get<T>(Token<T> token, ThemeVariant variant)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        VerifyOwns(token);

        return Read(Table(variant), token);
    }

    /// <summary>Makes a Theme that multiplies the Tokens that follow Density by a number in a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="scale">The multiplier, above <c>0</c>. It replaces the one this Theme had for the Density.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>. A Theme that inherits from it uses the multiplier too.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="scale"/> is not above <c>0</c>, or is not a number.</exception>
    public Theme WithDensityScale(Density density, float scale)
    {
        if (!(scale > 0f) || !float.IsFinite(scale))
            throw new ArgumentOutOfRangeException(nameof(scale), scale, "The multiplier of a Density must be above 0.");

        return new(_registry, Base, _own, _ownVariants, _density.WithScale(density, scale));
    }

    /// <summary>Makes a Theme that sets the value of a Token in a Density, which wins over the multiplier.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="density">The Density.</param>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value, in every Theme Variant. It replaces the value this Theme had for the Token in the Density.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public Theme With<T>(Density density, Token<T> token, T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(value);

        VerifyOwns(token);

        return new(_registry, Base, _own, _ownVariants, _density.WithValue(density, token.Index, value));
    }

    /// <summary>Makes a Theme that sets the value of a Token in a Density, from a Token and a value whose types are only known when the program runs.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value, which must be of the Token's <see cref="IToken.ValueType"/>.</param>
    /// <returns>The new Theme, with the same <see cref="Base"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry, or <paramref name="value"/> is not of the type of the Token's value.</exception>
    public Theme With(Density density, IToken token, object value) => new(_registry, Base, _own, _ownVariants, _density.WithValue(density, Check(token, value), value));

    /// <summary>Gets the multiplier this Theme uses for a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <returns>The multiplier this Theme or a base Theme sets; else, for a registered Density, the multiplier of its base times its scale; else <c>0.75</c> for compact, <c>1.25</c> for roomy and <c>1</c> for every other.</returns>
    public float GetDensityScale(Density density) => GetDensityScale(density, 0);

    /// <summary>Reads the value of a Token in this Theme, in a Variant and a Density.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <param name="variant">The Variant.</param>
    /// <param name="density">The Density.</param>
    /// <returns>The value this Theme or a base Theme sets for the Token in the Density; else the value the Density sets for the Token; else, for a Token that follows Density, the value in the Variant multiplied by the multiplier of the Density and not below its least value, where a registered Density multiplies the value of its base by its scale; else the value in the Variant.</returns>
    /// <remarks>
    /// <para>
    /// Reading allocates nothing.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public T Get<T>(Token<T> token, ThemeVariant variant, Density density)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        VerifyOwns(token);

        return Resolve(token, variant, density, 0);
    }

    /// <summary>Gets the multiplier this Theme uses for a Density, following the bases of registered Densities.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="depth">How many bases were followed.</param>
    /// <returns>The multiplier.</returns>
    private float GetDensityScale(Density density, int depth)
    {
        if (TryGetOwnScale(density, out var scale))
            return scale;

        if (depth < DensityRegistry.MaximumDepth && _registry.Densities.Find(density) is { } entry)
            return GetDensityScale(entry.BasedOn, depth + 1) * entry.Scale;

        return Density.DefaultScale(density);
    }

    /// <summary>Finds the multiplier that this Theme or a base Theme sets for a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="scale">The multiplier.</param>
    /// <returns><see langword="true"/> when a Theme sets one.</returns>
    private bool TryGetOwnScale(Density density, out float scale)
    {
        for (var theme = this; theme is not null; theme = theme.Base)
        {
            if (theme._density.TryGetScale(density, out scale))
                return true;
        }

        scale = 1f;

        return false;
    }

    /// <summary>Reads the value of a Token in a Variant and a Density.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <param name="variant">The Variant.</param>
    /// <param name="density">The Density.</param>
    /// <param name="depth">How many bases were followed.</param>
    /// <returns>The value.</returns>
    private T Resolve<T>(Token<T> token, ThemeVariant variant, Density density, int depth)
        where T : notnull
    {
        for (var theme = this; theme is not null; theme = theme.Base)
        {
            if (theme._density.TryGetValue(density, token.Index, out var explicitValue))
                return (T)explicitValue;
        }

        var value = Read(Table(variant), token);
        if (density == Density.Normal)
            return value;

        var entry = depth < DensityRegistry.MaximumDepth ? _registry.Densities.Find(density) : null;
        if (entry is not null && entry.TryGetValue(token.Index, out var densityValue))
            return (T)densityValue;

        if (typeof(T) != typeof(float) || !_registry.TryGetScaled(token.Index, out var minimum))
            return entry is null ? value : Resolve(token, variant, entry.BasedOn, depth + 1);

        float scaled;
        if (entry is null)
        {
            scaled = Unsafe.As<T, float>(ref value) * GetDensityScale(density, depth);
        }
        else if (TryGetOwnScale(density, out var own))
        {
            scaled = Unsafe.As<T, float>(ref value) * own;
        }
        else
        {
            var inherited = Resolve(token, variant, entry.BasedOn, depth + 1);
            scaled = Unsafe.As<T, float>(ref inherited) * entry.Scale;
        }

        if (minimum >= 0 && Table(variant)[minimum] is float least)
            scaled = Math.Max(scaled, least);
        else if (minimum >= 0)
            scaled = Math.Max(scaled, ((Token<float>)_registry.Tokens[minimum]).Default);

        return Unsafe.As<float, T>(ref scaled);
    }

    /// <summary>Reads the value of a Token in a Variant, only when the Theme or a base Theme sets it.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <param name="variant">The Variant.</param>
    /// <param name="value">The value, or the Token's default when none is set.</param>
    /// <returns><see langword="true"/> when the Theme or a base Theme sets the Token, for the Variant or for every Variant. This tells a Theme that styles something from one that leaves it at the default.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    public bool TryGet<T>(Token<T> token, ThemeVariant variant, out T value)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        VerifyOwns(token);
        var values = Table(variant);
        if (token.Index < values.Length && values[token.Index] is { } set)
        {
            value = (T)set;

            return true;
        }

        value = token.Default;

        return false;
    }

    /// <summary>Gets the resolved values of a Variant.</summary>
    /// <param name="variant">The Variant.</param>
    /// <returns>The values of the Variant, or those of no Variant when neither this Theme nor a base Theme defines it.</returns>
    private object?[] Table(ThemeVariant variant)
    {
        foreach (var candidate in _resolvedVariants)
        {
            if (candidate.Variant == variant)
                return candidate.Values;
        }

        return _resolved;
    }

    /// <summary>Reads a Token from a table.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="values">The table.</param>
    /// <param name="token">The Token.</param>
    /// <returns>The value in the table, or the Token's default where the table holds none.</returns>
    private static T Read<T>(object?[] values, Token<T> token)
        where T : notnull
    {
        var index = token.Index;

        return index < values.Length && values[index] is { } value ? (T)value : token.Default;
    }

    /// <summary>Resolves a table from what a Theme sets and what its base gives.</summary>
    /// <param name="length">The length of the table.</param>
    /// <param name="own">What the Theme sets for every Variant.</param>
    /// <param name="ownVariant">What the Theme sets for the Variant, or <see langword="null"/> when resolving no Variant.</param>
    /// <param name="inherited">What the base Theme gives, or <see langword="null"/> without a base Theme.</param>
    /// <returns>The table.</returns>
    private static object?[] Resolve(int length, object?[] own, object?[]? ownVariant, object?[]? inherited)
    {
        var values = new object?[length];
        for (var i = 0; i < length; i++)
            values[i] = At(ownVariant, i) ?? At(own, i) ?? At(inherited, i);

        return values;
    }

    /// <summary>Reads a slot of a table that may be shorter than the Tokens declared since.</summary>
    /// <param name="values">The table, or <see langword="null"/>.</param>
    /// <param name="index">The position of the Token.</param>
    /// <returns>The value, or <see langword="null"/> when the table holds none.</returns>
    private static object? At(object?[]? values, int index) => values is not null && index < values.Length ? values[index] : null;

    /// <summary>Finds what a set of tables holds for a Variant.</summary>
    /// <param name="tables">The tables.</param>
    /// <param name="variant">The Variant.</param>
    /// <returns>The values, or <see langword="null"/> when the tables hold none for the Variant.</returns>
    private static object?[]? Find(VariantValues[] tables, ThemeVariant variant)
    {
        foreach (var table in tables)
        {
            if (table.Variant == variant)
                return table.Values;
        }

        return null;
    }

    /// <summary>Copies a table of values with one more.</summary>
    /// <param name="values">The table.</param>
    /// <param name="index">The position of the Token.</param>
    /// <param name="value">The value.</param>
    /// <returns>The new table, long enough for every Token declared so far.</returns>
    private object?[] Set(object?[] values, int index, object value)
    {
        var copy = new object?[Math.Max(values.Length, _registry.Tokens.Count)];
        values.CopyTo(copy, 0);
        copy[index] = value;

        return copy;
    }

    /// <summary>Copies the values of the Variants with one more.</summary>
    /// <param name="variant">The Variant.</param>
    /// <param name="index">The position of the Token.</param>
    /// <param name="value">The value.</param>
    /// <returns>The new set of tables.</returns>
    private VariantValues[] SetVariant(ThemeVariant variant, int index, object value)
    {
        var current = Find(_ownVariants, variant) ?? [];
        var changed = new VariantValues(variant, Set(current, index, value));
        var copy = new List<VariantValues>(_ownVariants.Length + 1);
        var replaced = false;
        foreach (var table in _ownVariants)
        {
            if (table.Variant == variant)
            {
                copy.Add(changed);
                replaced = true;
            }
            else
                copy.Add(table);
        }

        if (!replaced)
            copy.Add(changed);

        return [.. copy];
    }

    /// <summary>Checks a Token and a value that are only known when the program runs.</summary>
    /// <param name="token">The Token.</param>
    /// <param name="value">The value.</param>
    /// <returns>The position of the Token.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="value"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry, or <paramref name="value"/> is not of the type of the Token's value.</exception>
    private int Check(IToken token, object value)
    {
        ArgumentNullException.ThrowIfNull(token);
        ArgumentNullException.ThrowIfNull(value);

        var index = _registry.IndexOf(token);
        if (index < 0)
            throw new ArgumentException($"The Token '{token.Name}' was not declared in the registry of this Theme.", nameof(token));

        if (!token.ValueType.IsInstanceOfType(value))
            throw new ArgumentException($"The Token '{token.Name}' holds a {token.ValueType.Name}, and the value is a {value.GetType().Name}.", nameof(value));

        return index;
    }

    /// <summary>Checks that a Token was declared in the registry of this Theme.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <exception cref="ArgumentException"><paramref name="token"/> was declared in another registry.</exception>
    private void VerifyOwns<T>(Token<T> token)
        where T : notnull
    {
        if (!ReferenceEquals(token.Registry, _registry))
            throw new ArgumentException($"The Token '{token.Name}' was not declared in the registry of this Theme.", nameof(token));
    }

    /// <summary>The values of the Tokens in one Variant.</summary>
    /// <param name="Variant">The Variant.</param>
    /// <param name="Values">The values, by the position of the Token.</param>
    private readonly record struct VariantValues(ThemeVariant Variant, object?[] Values);
}
