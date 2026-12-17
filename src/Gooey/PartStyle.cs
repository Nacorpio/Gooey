using System.Numerics;
using System.Runtime.CompilerServices;

namespace Gooey;

/// <summary>What a Component's Part looks like in each state, as Tokens: its fill, corner radius, text color and font.</summary>
/// <remarks>
/// <para>
/// A Part Style is declared once, in a static field, and shared by every Element of the Part. It is immutable: each
/// <c>With</c> method makes a new one. A property can have a Token for every state, and a Token for specific states that
/// overrides it. The rule for combined states is documented on <see cref="InteractionState"/>.
/// </para>
/// <para>
/// A Part Style is turned into a <see cref="PartStyleTable"/> for a Theme and a Variant once, and the table is kept for
/// them, so a thousand Elements of one Part share one table and a change of Theme builds one (ADR-0005). There are no
/// selectors that reach other Elements (ADR-0019): a Part Style only describes its own Part.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static readonly PartStyle ButtonRoot = PartStyle.Create("Button.Root")
///     .WithFill(Tokens.Surface)
///     .WithFill(InteractionState.Hover, Tokens.SurfaceHover)
///     .WithFill(InteractionState.Disabled, Tokens.SurfaceDisabled)
///     .WithCornerRadius(Tokens.RadiusMd);
///
/// static Element Button(ComponentSetup setup, Rect bounds)
/// {
///     var box = setup.AddBox(bounds, Color.Black);
///     var styler = setup.Style(box, ButtonRoot);   // A Behavior sets styler.State on pointer events.
///
///     return box;
/// }
/// </code>
/// </example>
public sealed class PartStyle
{
    /// <summary>The number of values a property can have: one for the idle Style and one for each state.</summary>
    private const int Slots = 7;

    /// <summary>The states in the order they win, from the highest priority down.</summary>
    private static readonly InteractionState[] _priority =
    [
        InteractionState.Disabled,
        InteractionState.Pressed,
        InteractionState.Hover,
        InteractionState.FocusVisible,
        InteractionState.Focused,
        InteractionState.InactiveWindow,
    ];

    /// <summary>For each combination of states, the mask of the states it holds, by position in <see cref="_priority"/>.</summary>
    private static readonly byte[] _priorityMask = BuildPriorityMasks();

    /// <summary>The slot of each position in <see cref="_priority"/>.</summary>
    private static readonly byte[] _prioritySlot = BuildPrioritySlots();

    /// <summary>The tables made for each Theme, until the Theme is collected.</summary>
    private readonly ConditionalWeakTable<Theme, TableSet> _tables = new();

    /// <summary>The table made without a Theme, from the defaults of the Tokens.</summary>
    private readonly Lock _defaultGate = new();

    /// <summary>The fill Tokens, by slot, with <see langword="null"/> where a slot sets none.</summary>
    private readonly Token<Color>?[] _fill;

    /// <summary>The corner radius Tokens, by slot.</summary>
    private readonly Token<float>?[] _cornerRadius;

    /// <summary>The text color Tokens, by slot.</summary>
    private readonly Token<Color>?[] _textColor;

    /// <summary>The font Tokens, by slot.</summary>
    private readonly Token<Font>?[] _font;

    /// <summary>The Style Variants the Part declares, each with the Part Style that sets what it changes.</summary>
    private readonly (StyleVariant Variant, PartStyle Overlay)[] _variants;

    /// <summary>The Style Variants that were reported as unknown, so each is reported once.</summary>
    private readonly HashSet<StyleVariant> _reported = [];

    /// <summary>The table made from the defaults, or <see langword="null"/> before the first one is asked for.</summary>
    private PartStyleTable? _defaults;

    /// <summary>The number of tables built.</summary>
    private int _tablesBuilt;

    /// <summary>Creates a Part Style from its Tokens.</summary>
    /// <param name="name">The name of the Part.</param>
    /// <param name="fill">The fill Tokens, which the Part Style owns.</param>
    /// <param name="cornerRadius">The corner radius Tokens, which the Part Style owns.</param>
    /// <param name="textColor">The text color Tokens, which the Part Style owns.</param>
    /// <param name="font">The font Tokens, which the Part Style owns.</param>
    /// <param name="variants">The Style Variants, which the Part Style owns.</param>
    private PartStyle(string name, Token<Color>?[] fill, Token<float>?[] cornerRadius, Token<Color>?[] textColor, Token<Font>?[] font, (StyleVariant Variant, PartStyle Overlay)[] variants)
    {
        Name = name;
        _variants = variants;
        _fill = fill;
        _cornerRadius = cornerRadius;
        _textColor = textColor;
        _font = font;
    }

    /// <summary>Gets the name of the Part, such as <c>Button.Root</c>.</summary>
    public string Name { get; }

    /// <summary>Gets the number of tables this Part Style has built, which grows by one for each Theme and Variant it was asked for, and not for each Element.</summary>
    public int TablesBuilt => Volatile.Read(ref _tablesBuilt);

    /// <summary>Creates a Part Style that sets nothing.</summary>
    /// <param name="name">The name of the Part, such as <c>Button.Root</c>.</param>
    /// <returns>The Part Style.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="name"/> is <see langword="null"/>.</exception>
    public static PartStyle Create(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        return new(name, new Token<Color>?[Slots], new Token<float>?[Slots], new Token<Color>?[Slots], new Token<Font>?[Slots], []);
    }

    /// <summary>Makes a Part Style whose fill is a Token in every state that does not set its own.</summary>
    /// <param name="token">The Token.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    public PartStyle WithFill(Token<Color> token) => WithFill(InteractionState.Idle, token);

    /// <summary>Makes a Part Style whose fill is a Token while a state is set.</summary>
    /// <param name="state">The state: <see cref="InteractionState.Idle"/> for every state that does not set its own, or one state.</param>
    /// <param name="token">The Token.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="state"/> is more than one state.</exception>
    public PartStyle WithFill(InteractionState state, Token<Color> token) => new(Name, Set(_fill, state, token), _cornerRadius, _textColor, _font, _variants);

    /// <summary>Makes a Part Style whose corner radius is a Token in every state that does not set its own.</summary>
    /// <param name="token">The Token, in physical pixels.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    public PartStyle WithCornerRadius(Token<float> token) => WithCornerRadius(InteractionState.Idle, token);

    /// <summary>Makes a Part Style whose corner radius is a Token while a state is set.</summary>
    /// <param name="state">The state: <see cref="InteractionState.Idle"/> for every state that does not set its own, or one state.</param>
    /// <param name="token">The Token, in physical pixels.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="state"/> is more than one state.</exception>
    public PartStyle WithCornerRadius(InteractionState state, Token<float> token) => new(Name, _fill, Set(_cornerRadius, state, token), _textColor, _font, _variants);

    /// <summary>Makes a Part Style whose text color is a Token in every state that does not set its own.</summary>
    /// <param name="token">The Token.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    public PartStyle WithTextColor(Token<Color> token) => WithTextColor(InteractionState.Idle, token);

    /// <summary>Makes a Part Style whose text color is a Token while a state is set.</summary>
    /// <param name="state">The state: <see cref="InteractionState.Idle"/> for every state that does not set its own, or one state.</param>
    /// <param name="token">The Token.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="state"/> is more than one state.</exception>
    public PartStyle WithTextColor(InteractionState state, Token<Color> token) => new(Name, _fill, _cornerRadius, Set(_textColor, state, token), _font, _variants);

    /// <summary>Makes a Part Style whose font is a Token in every state that does not set its own.</summary>
    /// <param name="token">The Token.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    public PartStyle WithFont(Token<Font> token) => WithFont(InteractionState.Idle, token);

    /// <summary>Makes a Part Style whose font is a Token while a state is set.</summary>
    /// <param name="state">The state: <see cref="InteractionState.Idle"/> for every state that does not set its own, or one state.</param>
    /// <param name="token">The Token.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="state"/> is more than one state.</exception>
    public PartStyle WithFont(InteractionState state, Token<Font> token) => new(Name, _fill, _cornerRadius, _textColor, Set(_font, state, token), _variants);

    /// <summary>Declares a Style Variant of the Part, and what it changes.</summary>
    /// <param name="variant">The Variant, which the Part does not declare yet.</param>
    /// <param name="configure">The function that sets what the Variant changes, on a Part Style that sets nothing yet. It runs now.</param>
    /// <returns>The new Part Style. This one does not change.</returns>
    /// <remarks>
    /// <para>
    /// A Variant sets Tokens for the properties and states it changes, such as <c>button.danger.surface</c>. A Theme
    /// styles the Variant by setting those Tokens. Where a Theme sets none of them, or there is no Theme, the Part keeps
    /// its default look, and so does every property and state the Variant does not set.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="configure"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="variant"/> is <see cref="StyleVariant.Default"/> or is already declared.</exception>
    public PartStyle WithVariant(StyleVariant variant, Func<PartStyle, PartStyle> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        if (variant == StyleVariant.Default)
            throw new ArgumentException("The default Variant is the Part's own look, which the Part Style sets itself.", nameof(variant));

        foreach (var (declared, _) in _variants)
        {
            if (declared == variant)
                throw new ArgumentException($"The Part '{Name}' already declares the Variant '{variant.Name}'.", nameof(variant));
        }

        var overlay = configure(Create(Name));

        return new(Name, _fill, _cornerRadius, _textColor, _font, [.. _variants, (variant, overlay)]);
    }

    /// <summary>Gets the table of this Part for a Theme and a Theme Variant, in the default look.</summary>
    /// <param name="theme">The Theme the Tokens are read in, or <see langword="null"/> to read their defaults.</param>
    /// <param name="variant">The Theme Variant the Tokens are read in.</param>
    /// <returns>The table.</returns>
    /// <exception cref="ArgumentException">The Part Style uses a Token of another registry than the Theme's.</exception>
    public PartStyleTable Resolve(Theme? theme, ThemeVariant variant) => Resolve(theme, variant, StyleVariant.Default);

    /// <summary>Gets the table of this Part for a Theme, a Theme Variant and a Style Variant, building it the first time.</summary>
    /// <param name="theme">The Theme the Tokens are read in, or <see langword="null"/> to read their defaults.</param>
    /// <param name="variant">The Theme Variant the Tokens are read in.</param>
    /// <param name="styleVariant">The Style Variant. One the Part does not declare is reported once, and gives the default look.</param>
    /// <returns>The table. It is the same one each time for the same Theme and Variants, until the Theme is collected.</returns>
    /// <exception cref="ArgumentException">The Part Style uses a Token of another registry than the Theme's.</exception>
    public PartStyleTable Resolve(Theme? theme, ThemeVariant variant, StyleVariant styleVariant)
    {
        var overlay = Find(styleVariant);
        if (overlay is null && styleVariant != StyleVariant.Default)
        {
            Report(styleVariant);
            styleVariant = StyleVariant.Default;
        }

        if (theme is null)
        {
            // Without a Theme nothing styles a Variant, so every Variant has the default look.
            lock (_defaultGate)
                return _defaults ??= Build(null, variant, null);
        }

        return _tables.GetValue(theme, static _ => new()).Get(this, theme, variant, styleVariant, overlay);
    }

    /// <summary>Finds the Part Style that sets what a Style Variant changes.</summary>
    /// <param name="variant">The Variant.</param>
    /// <returns>The Part Style, or <see langword="null"/> for the default Variant and for one the Part does not declare.</returns>
    private PartStyle? Find(StyleVariant variant)
    {
        foreach (var (declared, overlay) in _variants)
        {
            if (declared == variant)
                return overlay;
        }

        return null;
    }

    /// <summary>Reports a Style Variant that the Part does not declare, once for each.</summary>
    /// <param name="variant">The Variant.</param>
    private void Report(StyleVariant variant)
    {
        lock (_reported)
        {
            if (!_reported.Add(variant))
                return;
        }

        StyleDiagnostics.Report($"The Part '{Name}' declares no Style Variant named '{variant.Name}'. It is drawn in its default look.");
    }

    /// <summary>Builds a table.</summary>
    /// <param name="theme">The Theme, or <see langword="null"/> for the defaults.</param>
    /// <param name="variant">The Theme Variant.</param>
    /// <param name="overlay">The Part Style of the Style Variant, or <see langword="null"/> for the default look.</param>
    /// <returns>The table.</returns>
    private PartStyleTable Build(Theme? theme, ThemeVariant variant, PartStyle? overlay)
    {
        Interlocked.Increment(ref _tablesBuilt);

        var fill = Read(_fill, theme, variant, overlay?._fill);
        var cornerRadius = Read(_cornerRadius, theme, variant, overlay?._cornerRadius);
        var textColor = Read(_textColor, theme, variant, overlay?._textColor);
        var font = Read(_font, theme, variant, overlay?._font);
        var fillPresent = Present(fill);
        var radiusPresent = Present(cornerRadius);
        var textPresent = Present(textColor);
        var fontPresent = Present(font);

        // Most combinations of states look alike, so a table keeps each distinct Style once and an index of 64 bytes into them.
        var index = new byte[PartStyleTable.Combinations];
        Span<int> keys = stackalloc int[PartStyleTable.Combinations];
        var distinct = 0;
        for (var combination = 0; combination < index.Length; combination++)
        {
            var key = Winner(fillPresent, combination) | (Winner(radiusPresent, combination) << 3) | (Winner(textPresent, combination) << 6) | (Winner(fontPresent, combination) << 9);
            var found = keys[..distinct].IndexOf(key);
            if (found < 0)
            {
                found = distinct;
                keys[distinct++] = key;
            }

            index[combination] = (byte)found;
        }

        var styles = new ResolvedStyle[distinct];
        for (var i = 0; i < styles.Length; i++)
        {
            var key = keys[i];
            styles[i] = new(fill[key & 7], cornerRadius[(key >> 3) & 7], textColor[(key >> 6) & 7], font[(key >> 9) & 7]);
        }

        return new(index, styles);
    }

    /// <summary>Finds which states of the priority order have a value.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="values">The values by slot.</param>
    /// <returns>A mask with bit <c>i</c> set when the state at position <c>i</c> of the priority order sets a value.</returns>
    private static int Present<T>(T?[] values)
        where T : struct
    {
        var present = 0;
        for (var i = 0; i < _priority.Length; i++)
        {
            if (values[Slot(_priority[i])] is not null)
                present |= 1 << i;
        }

        return present;
    }

    /// <summary>Finds the slot that wins for a combination of states.</summary>
    /// <param name="present">The mask of <see cref="Present{T}"/>.</param>
    /// <param name="combination">The combination of states, by their bits.</param>
    /// <returns>The slot of the state that wins, or <c>0</c>, the idle slot, when none of the states set the property.</returns>
    private static int Winner(int present, int combination)
    {
        var matching = _priorityMask[combination] & present;

        return matching == 0 ? 0 : _prioritySlot[BitOperations.TrailingZeroCount(matching)];
    }

    /// <summary>Makes the mask of the priority order for each combination of states.</summary>
    /// <returns>For each combination, a mask with bit <c>i</c> set when the state at position <c>i</c> of the priority order is in it.</returns>
    private static byte[] BuildPriorityMasks()
    {
        var masks = new byte[PartStyleTable.Combinations];
        for (var combination = 0; combination < masks.Length; combination++)
        {
            for (var i = 0; i < _priority.Length; i++)
            {
                if (((InteractionState)combination & _priority[i]) != 0)
                    masks[combination] |= (byte)(1 << i);
            }
        }

        return masks;
    }

    /// <summary>Makes the slot of each position of the priority order.</summary>
    /// <returns>The slots.</returns>
    private static byte[] BuildPrioritySlots()
    {
        var slots = new byte[_priority.Length];
        for (var i = 0; i < slots.Length; i++)
            slots[i] = (byte)Slot(_priority[i]);

        return slots;
    }

    /// <summary>Reads the Tokens of one property.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="tokens">The Tokens by slot.</param>
    /// <param name="theme">The Theme, or <see langword="null"/> for the defaults.</param>
    /// <param name="variant">The Theme Variant.</param>
    /// <param name="variantTokens">The Tokens of a Style Variant by slot, or <see langword="null"/> for the default look. A slot of it takes over only where the Theme sets its Token.</param>
    /// <returns>The values by slot, with <see langword="null"/> where a slot sets none.</returns>
    private static T?[] Read<T>(Token<T>?[] tokens, Theme? theme, ThemeVariant variant, Token<T>?[]? variantTokens)
        where T : struct
    {
        var values = new T?[Slots];
        for (var slot = 0; slot < Slots; slot++)
        {
            if (variantTokens?[slot] is { } styled && theme is not null && theme.TryGet(styled, variant, out var styledValue))
                values[slot] = styledValue;
            else if (tokens[slot] is { } token)
                values[slot] = theme is null ? token.Default : theme.Get(token, variant);
        }

        return values;
    }

    /// <summary>Copies the Tokens of a property with one more.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="tokens">The Tokens by slot.</param>
    /// <param name="state">The state: idle or one state.</param>
    /// <param name="token">The Token.</param>
    /// <returns>The new Tokens.</returns>
    private static Token<T>?[] Set<T>(Token<T>?[] tokens, InteractionState state, Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        var slot = Slot(state);
        var copy = (Token<T>?[])tokens.Clone();
        copy[slot] = token;

        return copy;
    }

    /// <summary>Gets the slot of a state.</summary>
    /// <param name="state">Idle or one state.</param>
    /// <returns>The slot, <c>0</c> for idle.</returns>
    /// <exception cref="ArgumentException"><paramref name="state"/> is more than one state.</exception>
    private static int Slot(InteractionState state) => state switch
    {
        InteractionState.Idle => 0,
        InteractionState.Hover => 1,
        InteractionState.Pressed => 2,
        InteractionState.Focused => 3,
        InteractionState.Disabled => 4,
        InteractionState.InactiveWindow => 5,
        InteractionState.FocusVisible => 6,
        _ => throw new ArgumentException($"A Style is set for Idle or for one state, and {state} is more than one.", nameof(state)),
    };

    /// <summary>The tables made for one Theme, one for each Variant asked for.</summary>
    private sealed class TableSet
    {
        /// <summary>Guards the tables.</summary>
        private readonly Lock _gate = new();

        /// <summary>The Variants asked for and their tables.</summary>
        private readonly List<(ThemeVariant Variant, StyleVariant Style, PartStyleTable Table)> _tables = [];

        /// <summary>Gets the table of a Theme Variant and a Style Variant, building it the first time.</summary>
        /// <param name="owner">The Part Style that builds it.</param>
        /// <param name="theme">The Theme.</param>
        /// <param name="variant">The Theme Variant.</param>
        /// <param name="style">The Style Variant.</param>
        /// <param name="overlay">The Part Style of the Style Variant, or <see langword="null"/> for the default look.</param>
        /// <returns>The table.</returns>
        public PartStyleTable Get(PartStyle owner, Theme theme, ThemeVariant variant, StyleVariant style, PartStyle? overlay)
        {
            lock (_gate)
            {
                foreach (var entry in _tables)
                {
                    if (entry.Variant == variant && entry.Style == style)
                        return entry.Table;
                }

                var table = owner.Build(theme, variant, overlay);
                _tables.Add((variant, style, table));

                return table;
            }
        }
    }
}
