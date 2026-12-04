namespace Gooey;

/// <summary>The default <see cref="IHotReloadStrategy"/>: an update affects the Components declared in the types it changed, and every Component when it changed anything else.</summary>
/// <remarks>
/// <para>A lambda, a local function or another method the compiler generates belongs to the type it is written in.</para>
/// <para>
/// A changed type that declares no mounted Component, such as a helper or a props record, may be used by any Component,
/// so then every Component is affected; so it is when the changed types are not known. A change to a type that declares
/// mounted Components affects only those, even when Components of other types call into it.
/// </para>
/// </remarks>
public sealed class DeclaringTypeHotReloadStrategy : IHotReloadStrategy
{
    /// <summary>Gets the Strategy <see cref="HotReload"/> uses unless another is set.</summary>
    public static DeclaringTypeHotReloadStrategy Default { get; } = new();

    /// <inheritdoc/>
    public Predicate<Delegate> SelectAffected(IReadOnlyList<Type>? updatedTypes, IReadOnlySet<Type> componentTypes)
    {
        ArgumentNullException.ThrowIfNull(componentTypes);

        if (updatedTypes is null)
            return static _ => true;

        var declaring = componentTypes.Select(WrittenType).OfType<Type>().ToHashSet();
        var updated = updatedTypes.Select(WrittenType).OfType<Type>().ToHashSet();
        if (!updated.IsSubsetOf(declaring))
            return static _ => true;

        return component => WrittenType(component.Method.DeclaringType) is { } type && updated.Contains(type);
    }

    /// <summary>Gets the type from the source code that holds a type.</summary>
    /// <param name="type">The type, which the compiler may have generated.</param>
    /// <returns>The type itself or the closest one around it that is written in the source, or <see langword="null"/> when there is none.</returns>
    private static Type? WrittenType(Type? type)
    {
        // The compiler starts the names of the types it generates for lambdas and closures with a "<", which no name in the source can.
        while (type is not null && type.Name.StartsWith('<'))
            type = type.DeclaringType;

        return type is { IsGenericType: true } ? type.GetGenericTypeDefinition() : type;
    }
}
