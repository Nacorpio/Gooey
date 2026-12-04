namespace Gooey.Commands;

/// <summary>The modifier keys held down during one key stroke of a Key Binding.</summary>
[Flags]
public enum KeyModifiers
{
    /// <summary>No modifier key.</summary>
    None = 0,

    /// <summary>The Control key, written <c>Ctrl</c>.</summary>
    Ctrl = 1,

    /// <summary>The Alt key, written <c>Alt</c>.</summary>
    Alt = 2,

    /// <summary>The Shift key, written <c>Shift</c>.</summary>
    Shift = 4,

    /// <summary>The Windows or Command key, written <c>Meta</c>.</summary>
    Meta = 8,
}
