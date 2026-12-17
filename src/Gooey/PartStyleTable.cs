namespace Gooey;

/// <summary>The Style of a Part for every combination of states, made once for a Theme and a Variant.</summary>
/// <remarks>
/// <para>
/// A table is flat: it covers each of the 64 combinations of <see cref="InteractionState"/>, so changing a state is a read
/// at a new index. It keeps each distinct <see cref="ResolvedStyle"/> once, with a byte for each combination that says which,
/// because most combinations look alike. It never changes.
/// </para>
/// </remarks>
public sealed class PartStyleTable
{
    /// <summary>The number of combinations of the six states.</summary>
    internal const int Combinations = 64;

    /// <summary>For each combination of states, by its bits, the position of its Style in <see cref="_styles"/>.</summary>
    private readonly byte[] _index;

    /// <summary>The distinct Styles.</summary>
    private readonly ResolvedStyle[] _styles;

    /// <summary>Creates a table from its Styles.</summary>
    /// <param name="index">The position of the Style of each combination of states, by the bits of the state, which the table owns.</param>
    /// <param name="styles">The distinct Styles, which the table owns.</param>
    internal PartStyleTable(byte[] index, ResolvedStyle[] styles) => (_index, _styles) = (index, styles);

    /// <summary>Gets the Style for a combination of states.</summary>
    /// <param name="state">The states that are set. A value with bits beyond the six states is read as its six.</param>
    public ResolvedStyle this[InteractionState state] => _styles[_index[(int)state & (Combinations - 1)]];
}
