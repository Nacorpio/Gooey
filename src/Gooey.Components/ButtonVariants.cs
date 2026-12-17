namespace Gooey.Components;

/// <summary>The Style Variants of a <see cref="Button"/>, so the IDE lists them and a typo does not compile.</summary>
/// <remarks>
/// <para>
/// A Theme styles a Variant by the Tokens the Part Styles of <see cref="ButtonParts"/> name for it, and can define more
/// Variants than these, because a <see cref="StyleVariant"/> is only a name.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var props = new ButtonProps("Delete") { Variant = ButtonVariants.Danger };
/// </code>
/// </example>
public static class ButtonVariants
{
    /// <summary>Gets the Variant of the main action of a screen, filled with the accent color.</summary>
    public static StyleVariant Primary { get; } = new("primary");

    /// <summary>Gets the Variant of an ordinary action, on a muted face. It is the look of a Button that asks for no Variant.</summary>
    public static StyleVariant Secondary { get; } = new("secondary");

    /// <summary>Gets the Variant of a quiet action, with no face until the pointer is over it.</summary>
    public static StyleVariant Ghost { get; } = new("ghost");

    /// <summary>Gets the Variant of an action that destroys something, filled with the danger color.</summary>
    public static StyleVariant Danger { get; } = new("danger");
}
