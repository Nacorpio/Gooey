namespace Gooey;

public sealed partial class ComponentSetup
{
    /// <summary>Reads the value of a Token where the Component is mounted.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <returns>The value of the Token, which is its default when no Theme sets it.</returns>
    /// <remarks>
    /// <para>
    /// The value comes from the nearest <see cref="Theme"/> in the <see cref="Environment"/>, and is the Token's default
    /// when the Environment holds none. Reading allocates nothing and can happen at any time, also after the Component
    /// has run.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The Environment holds a <see cref="Theme"/> of another registry than the one that declared <paramref name="token"/>.</exception>
    public T Read<T>(Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        return Environment.TryGet<Theme>(out var theme) ? theme.Get(token) : token.Default;
    }
}
