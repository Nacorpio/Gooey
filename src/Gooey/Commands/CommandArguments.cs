namespace Gooey.Commands;

/// <summary>The arguments of one Command invocation, keyed by parameter name.</summary>
/// <example>
/// <code language="csharp">
/// registry.Invoke("message.send", new(new Dictionary&lt;string, object?&gt; { ["Text"] = "Hello" }));
/// </code>
/// </example>
/// <param name="values">The argument values, keyed by the Command record's parameter names.</param>
public sealed class CommandArguments(IReadOnlyDictionary<string, object?> values)
{
    /// <summary>Gets arguments with no values, for Commands without parameters or with only optional ones.</summary>
    public static CommandArguments Empty { get; } = new(new Dictionary<string, object?>());

    /// <summary>Gets a required argument.</summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <param name="name">The parameter name.</param>
    /// <returns>The argument value.</returns>
    /// <exception cref="ArgumentException">The argument is missing, or its value is not a <typeparamref name="T"/>.</exception>
    public T Get<T>(string name)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        if (!values.TryGetValue(name, out var value))
            throw new ArgumentException($"The Command argument '{name}' is missing.", nameof(name));

        return Convert<T>(name, value);
    }

    /// <summary>Gets an optional argument.</summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <param name="name">The parameter name.</param>
    /// <param name="defaultValue">The value to return when the argument is missing.</param>
    /// <returns>The argument value, or <paramref name="defaultValue"/> when it is missing.</returns>
    /// <exception cref="ArgumentException">The value is not a <typeparamref name="T"/>.</exception>
    public T GetOptional<T>(string name, T defaultValue)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);

        return values.TryGetValue(name, out var value) ? Convert<T>(name, value) : defaultValue;
    }

    /// <summary>Checks that an argument value has the parameter's type.</summary>
    /// <typeparam name="T">The type of the parameter.</typeparam>
    /// <param name="name">The parameter name.</param>
    /// <param name="value">The argument value.</param>
    /// <returns>The value as a <typeparamref name="T"/>.</returns>
    /// <exception cref="ArgumentException">The value is not a <typeparamref name="T"/>.</exception>
    private static T Convert<T>(string name, object? value)
    {
        if (value is T typed)
            return typed;

        if (value is null && default(T) is null)
            return default!;

        throw new ArgumentException($"The Command argument '{name}' must be a {typeof(T).Name}.", nameof(name));
    }
}
