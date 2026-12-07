namespace Gooey;

/// <summary>A declared Token without its value type, so a registry can list Tokens of every type.</summary>
/// <remarks>
/// <para>
/// Code that knows the type of a Token uses <see cref="Token{T}"/>. This interface is for tools that walk all Tokens,
/// such as the schema of a Theme. <see cref="DefaultValue"/> boxes a value type, so do not read it per frame.
/// </para>
/// </remarks>
public interface IToken
{
    /// <summary>Gets the name of the Token, such as <c>color.accent</c>.</summary>
    public string Name { get; }

    /// <summary>Gets the type of the Token's value.</summary>
    public Type ValueType { get; }

    /// <summary>Gets what the Token is for, in one sentence.</summary>
    public string Description { get; }

    /// <summary>Gets the value the Token has when no Theme sets it.</summary>
    public object DefaultValue { get; }
}
