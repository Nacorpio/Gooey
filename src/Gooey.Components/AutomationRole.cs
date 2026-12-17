namespace Gooey.Components;

/// <summary>What an Element is to a screen reader or an Agent, declared as data by the Behavior that makes the Element work.</summary>
/// <remarks>
/// <para>
/// The roles are declared before the Automation Tree exists (ADR-0009), so a Component states what it is today and the
/// tree reads it once Automation lands. The list grows with the built-in Components.
/// </para>
/// </remarks>
public enum AutomationRole : byte
{
    /// <summary>The Element has no role of its own, and is not announced.</summary>
    None,

    /// <summary>The Element is a button that runs an action when it is invoked.</summary>
    Button,

    /// <summary>The Element is a link that goes somewhere when it is invoked.</summary>
    Link,

    /// <summary>The Element is a picture, such as an icon that carries meaning alone.</summary>
    Image,

    /// <summary>The Element is a button that is pressed or not, and stays so until it is invoked again.</summary>
    ToggleButton,

    /// <summary>The Element is a box that is checked, unchecked or, for some, mixed.</summary>
    Checkbox,

    /// <summary>The Element is a switch that is on or off.</summary>
    Switch,
}
