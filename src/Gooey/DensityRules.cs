namespace Gooey;

/// <summary>What a Theme sets for Densities: a multiplier for some Densities and explicit Token values for some, which never change once made.</summary>
internal sealed class DensityRules
{
    /// <summary>The rules of a Theme that sets nothing for any Density.</summary>
    public static readonly DensityRules Empty = new([], []);

    /// <summary>The multipliers.</summary>
    private readonly (Density Density, float Scale)[] _scales;

    /// <summary>The explicit values.</summary>
    private readonly (Density Density, int Token, object Value)[] _values;

    /// <summary>Creates rules.</summary>
    /// <param name="scales">The multipliers, which the rules own.</param>
    /// <param name="values">The explicit values, which the rules own.</param>
    private DensityRules((Density, float)[] scales, (Density, int, object)[] values)
    {
        _scales = scales;
        _values = values;
    }

    /// <summary>Makes rules with a multiplier set for a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="scale">The multiplier, which replaces the one the rules had.</param>
    /// <returns>The new rules.</returns>
    public DensityRules WithScale(Density density, float scale)
    {
        var scales = _scales.Where(entry => entry.Density != density).Append((density, scale)).ToArray();

        return new(scales, _values);
    }

    /// <summary>Makes rules with an explicit value set for a Token in a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="token">The position of the Token.</param>
    /// <param name="value">The value, which replaces the one the rules had.</param>
    /// <returns>The new rules.</returns>
    public DensityRules WithValue(Density density, int token, object value)
    {
        var values = _values.Where(entry => entry.Density != density || entry.Token != token).Append((density, token, value)).ToArray();

        return new(_scales, values);
    }

    /// <summary>Finds the multiplier set for a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="scale">The multiplier.</param>
    /// <returns><see langword="true"/> when the rules set one.</returns>
    public bool TryGetScale(Density density, out float scale)
    {
        foreach (var entry in _scales)
        {
            if (entry.Density == density)
            {
                scale = entry.Scale;

                return true;
            }
        }

        scale = 1f;

        return false;
    }

    /// <summary>Finds the explicit value set for a Token in a Density.</summary>
    /// <param name="density">The Density.</param>
    /// <param name="token">The position of the Token.</param>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> when the rules set one.</returns>
    public bool TryGetValue(Density density, int token, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out object? value)
    {
        foreach (var entry in _values)
        {
            if (entry.Density == density && entry.Token == token)
            {
                value = entry.Value;

                return true;
            }
        }

        value = null;

        return false;
    }
}
