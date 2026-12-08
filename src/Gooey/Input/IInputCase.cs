namespace Gooey.Input;

/// <summary>A case of <see cref="InputEvent"/>, which lets an Interceptor ask for only the events of that case without boxing.</summary>
/// <typeparam name="TSelf">The case type itself.</typeparam>
public interface IInputCase<TSelf>
    where TSelf : struct, IInputCase<TSelf>
{
    /// <summary>Reads this case out of an Input Event.</summary>
    /// <param name="input">The Input Event.</param>
    /// <param name="value">The case, or the default value when the Input Event holds another.</param>
    /// <returns><see langword="true"/> when the Input Event holds this case.</returns>
    public static abstract bool TryGet(in InputEvent input, out TSelf value);
}
