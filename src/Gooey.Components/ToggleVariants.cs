namespace Gooey.Components;

/// <summary>The Style Variants that <see cref="Toggleable"/> chooses between, so a Part Style can look different when its Element is on.</summary>
/// <remarks>
/// <para>
/// The unchecked look is the default one, <see cref="StyleVariant.Default"/>, so a Part Style declares only
/// <see cref="Checked"/> and <see cref="Mixed"/>. <see cref="Checkbox"/> and <see cref="Switch"/> declare them in
/// <see cref="CheckboxParts"/> and <see cref="SwitchParts"/>, and a Theme restyles them with Tokens.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var part = PartStyle.Create("Tag.Root")
///     .WithFill(GooeyTokens.Control)
///     .WithVariant(ToggleVariants.Checked, static variant =&gt; variant.WithFill(GooeyTokens.Accent));
/// </code>
/// </example>
public static class ToggleVariants
{
    /// <summary>Gets the Variant of an Element that is on: checked, switched on, or pressed in.</summary>
    public static StyleVariant Checked { get; } = new("checked");

    /// <summary>Gets the Variant of an Element that is neither on nor off, such as a Checkbox that stands for a group of which only some are checked.</summary>
    public static StyleVariant Mixed { get; } = new("mixed");
}
