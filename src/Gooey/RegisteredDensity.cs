namespace Gooey;

/// <summary>A Density that was registered, checked, and resolved to what a Theme reads, which never changes once made.</summary>
/// <param name="Density">The Density.</param>
/// <param name="DisplayName">The name shown to the user.</param>
/// <param name="BasedOn">The Density it resolves through.</param>
/// <param name="Scale">The multiplier on the base's values for the Tokens that follow Density.</param>
/// <param name="Tokens">The positions of the Tokens with explicit values.</param>
/// <param name="Values">The explicit values, in the order of <paramref name="Tokens"/>.</param>
internal sealed record RegisteredDensity(Density Density, string DisplayName, Density BasedOn, float Scale, int[] Tokens, object[] Values)
{
    /// <summary>Finds the explicit value of a Token.</summary>
    /// <param name="token">The position of the Token.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the Density sets the Token.</returns>
    public bool TryGetValue(int token, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out object? value)
    {
        for (var i = 0; i < Tokens.Length; i++)
        {
            if (Tokens[i] == token)
            {
                value = Values[i];

                return true;
            }
        }

        value = null;

        return false;
    }
}
