namespace Gooey;

/// <summary>A Strategy that decides which Components a Hot Reload update affects, set with <see cref="HotReload.Strategy"/>.</summary>
/// <example>
/// <code language="csharp">
/// public sealed class Everything : IHotReloadStrategy
/// {
///     public Predicate&lt;Delegate&gt; SelectAffected(IReadOnlyList&lt;Type&gt;? updatedTypes, IReadOnlySet&lt;Type&gt; componentTypes) =&gt; static _ =&gt; true;
/// }
///
/// HotReload.Strategy = new Everything();
/// </code>
/// </example>
public interface IHotReloadStrategy
{
    /// <summary>Chooses the Components to mount again after an update.</summary>
    /// <param name="updatedTypes">The types whose code changed, or <see langword="null"/> when they are not known.</param>
    /// <param name="componentTypes">The types that declare a Component that was mounted in any window, as the <see cref="System.Reflection.MemberInfo.DeclaringType"/> of its method.</param>
    /// <returns>A test that is <see langword="true"/> for each mounted Component to unmount and mount again. A window calls it on its UI thread.</returns>
    /// <remarks>
    /// <para>
    /// A window asks about its mounted Components and mounts the topmost affected ones again, which mounts everything
    /// inside them too. A Component that failed in an earlier update is tried again whatever the answer.
    /// </para>
    /// </remarks>
    public Predicate<Delegate> SelectAffected(IReadOnlyList<Type>? updatedTypes, IReadOnlySet<Type> componentTypes);
}
