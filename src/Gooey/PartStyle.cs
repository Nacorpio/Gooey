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
    private const int Slots = 6;

    /// <summary>The states in the order they win, from the highest priority down.</summary>
    private static readonly InteractionState[] _priority =
    [
        InteractionState.Disabled,
        InteractionState.Pressed,
        InteractionState.Hover,
        InteractionState.Focused,
        InteractionState.InactiveWindow,
    ];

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
    private PartStyle(string name, Token<Color>?[] fill, Token<float>?[] cornerRadius, Token<Color>?[] textColor, Token<Font>?[] font)
    {
        Name = name;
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

        return new(name, new Token<Color>?[Slots], new Token<float>?[Slots], new Token<Color>?[Slots], new Token<Font>?[Slots]);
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
    public PartStyle WithFill(InteractionState state, Token<Color> token) => new(Name, Set(_fill, state, token), _cornerRadius, _textColor, _font);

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
    public PartStyle WithCornerRadius(InteractionState state, Token<float> token) => new(Name, _fill, Set(_cornerRadius, state, token), _textColor, _font);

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
    public PartStyle WithTextColor(InteractionState state, Token<Color> token) => new(Name, _fill, _cornerRadius, Set(_textColor, state, token), _font);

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
    public PartStyle WithFont(InteractionState state, Token<Font> token) => new(Name, _fill, _cornerRadius, _textColor, Set(_font, state, token));

    /// <summary>Gets the table of this Part for a Theme and a Variant, building it the first time.</summary>
    /// <param name="theme">The Theme the Tokens are read in, or <see langword="null"/> to read their defaults.</param>
    /// <param name="variant">The Variant the Tokens are read in.</param>
    /// <returns>The table. It is the same one each time for the same Theme and Variant, until the Theme is collected.</returns>
    /// <exception cref="ArgumentException">The Part Style uses a Token of another registry than the Theme's.</exception>
    public PartStyleTable Resolve(Theme? theme, ThemeVariant variant)
    {
        if (theme is null)
        {
            lock (_defaultGate)
                return _defaults ??= Build(null, variant);
        }

        return _tables.GetValue(theme, static _ => new()).Get(this, theme, variant);
    }

    /// <summary>Builds a table.</summary>
    /// <param name="theme">The Theme, or <see langword="null"/> for the defaults.</param>
    /// <param name="variant">The Variant.</param>
    /// <returns>The table.</returns>
    private PartStyleTable Build(Theme? theme, ThemeVariant variant)
    {
        Interlocked.Increment(ref _tablesBuilt);

        var fill = Read(_fill, theme, variant);
        var cornerRadius = Read(_cornerRadius, theme, variant);
        var textColor = Read(_textColor, theme, variant);
        var font = Read(_font, theme, variant);
        var styles = new ResolvedStyle[PartStyleTable.Combinations];
        for (var combination = 0; combination < styles.Length; combination++)
        {
            var state = (InteractionState)combination;
            styles[combination] = new(Pick(fill, state), Pick(cornerRadius, state), Pick(textColor, state), Pick(font, state));
        }

        return new(styles);
    }

    /// <summary>Reads the Tokens of one property.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="tokens">The Tokens by slot.</param>
    /// <param name="theme">The Theme, or <see langword="null"/> for the defaults.</param>
    /// <param name="variant">The Variant.</param>
    /// <returns>The values by slot, with <see langword="null"/> where a slot sets none.</returns>
    private static T?[] Read<T>(Token<T>?[] tokens, Theme? theme, ThemeVariant variant)
        where T : struct
    {
        var values = new T?[Slots];
        for (var slot = 0; slot < Slots; slot++)
        {
            if (tokens[slot] is { } token)
                values[slot] = theme is null ? token.Default : theme.Get(token, variant);
        }

        return values;
    }

    /// <summary>Picks the value of a property for a combination of states.</summary>
    /// <typeparam name="T">The type of the property.</typeparam>
    /// <param name="values">The values by slot.</param>
    /// <param name="state">The combination of states.</param>
    /// <returns>The value of the state that wins, else the idle value, else <see langword="null"/>.</returns>
    private static T? Pick<T>(T?[] values, InteractionState state)
        where T : struct
    {
        foreach (var candidate in _priority)
        {
            if ((state & candidate) != 0 && values[Slot(candidate)] is { } value)
                return value;
        }

        return values[0];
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
        _ => throw new ArgumentException($"A Style is set for Idle or for one state, and {state} is more than one.", nameof(state)),
    };

    /// <summary>The tables made for one Theme, one for each Variant asked for.</summary>
    private sealed class TableSet
    {
        /// <summary>Guards the tables.</summary>
        private readonly Lock _gate = new();

        /// <summary>The Variants asked for and their tables.</summary>
        private List<(ThemeVariant Variant, PartStyleTable Table)> _tables = [];

        /// <summary>Gets the table of a Variant, building it the first time.</summary>
        /// <param name="owner">The Part Style that builds it.</param>
        /// <param name="theme">The Theme.</param>
        /// <param name="variant">The Variant.</param>
        /// <returns>The table.</returns>
        public PartStyleTable Get(PartStyle owner, Theme theme, ThemeVariant variant)
        {
            lock (_gate)
            {
                foreach (var entry in _tables)
                {
                    if (entry.Variant == variant)
                        return entry.Table;
                }

                var table = owner.Build(theme, variant);
                _tables.Add((variant, table));

                return table;
            }
        }
    }
}
