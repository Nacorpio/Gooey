namespace Gooey;

/// <summary>The Style of a Part for every combination of states, made once for a Theme and a Variant.</summary>
/// <remarks>
/// <para>
/// A table is flat: it holds one <see cref="ResolvedStyle"/> for each of the 64 combinations of
/// <see cref="InteractionState"/>, so changing a state is a read at a new index. It never changes.
/// </para>
/// </remarks>
public sealed class PartStyleTable
{
    /// <summary>The number of combinations of the six states.</summary>
    internal const int Combinations = 64;

    /// <summary>The Styles, by the bits of the state.</summary>
    private readonly ResolvedStyle[] _styles;

    /// <summary>Creates a table from its Styles.</summary>
    /// <param name="styles">The Styles, by the bits of the state, which the table owns.</param>
    internal PartStyleTable(ResolvedStyle[] styles) => _styles = styles;

    /// <summary>Gets the Style for a combination of states.</summary>
    /// <param name="state">The states that are set. A value with bits beyond the six states is read as its six.</param>
    public ResolvedStyle this[InteractionState state] => _styles[(int)state & (Combinations - 1)];
}
