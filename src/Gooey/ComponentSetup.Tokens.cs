namespace Gooey;

public sealed partial class ComponentSetup
{
    /// <summary>Reads the value of a Token where the Component is mounted.</summary>
    /// <typeparam name="T">The type of the Token's value.</typeparam>
    /// <param name="token">The Token.</param>
    /// <returns>The value of the Token, which is its default when no Theme sets it.</returns>
    /// <remarks>
    /// <para>
    /// Reading allocates nothing and can happen at any time, also after the Component has run.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> is <see langword="null"/>.</exception>
    public T Read<T>(Token<T> token)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(token);

        return token.Default;
    }
}
