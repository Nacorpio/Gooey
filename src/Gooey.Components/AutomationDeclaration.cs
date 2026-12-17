namespace Gooey.Components;

/// <summary>The role, name and state an Element declares for the Automation Tree.</summary>
/// <remarks>
/// <para>
/// It is plain data, so reading it allocates nothing. A Behavior such as <see cref="Pressable"/> builds one from what it
/// knows, and the Automation Tree reads it when it exists (ADR-0009).
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var pressable = box.AddBehavior(new Pressable { Name = "Save" });
/// var declared = pressable.Automation;   // Button, "Save", None.
/// </code>
/// </example>
/// <param name="Role">What the Element is.</param>
/// <param name="Name">The name that is announced, or <see langword="null"/> when the Element has none.</param>
/// <param name="States">The states that are announced.</param>
public readonly record struct AutomationDeclaration(AutomationRole Role, string? Name, AutomationStates States);
