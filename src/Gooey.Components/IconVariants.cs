namespace Gooey.Components;

/// <summary>The Style Variants of an <see cref="Icon"/>: the color role it is drawn in.</summary>
/// <remarks>
/// <para>
/// The default look, which an Icon has when it asks for no Variant, is the text color. A Theme restyles a Variant by
/// setting the color Tokens the Part Style of <see cref="IconParts.Glyph"/> names for it, and can define more Variants
/// because a <see cref="StyleVariant"/> is only a name.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var warning = new IconProps("triangle-alert") { Variant = IconVariants.Warning };
/// </code>
/// </example>
public static class IconVariants
{
    /// <summary>Gets the Variant of an icon that supports text without competing with it, drawn in the muted text color.</summary>
    public static StyleVariant Muted { get; } = new("muted");

    /// <summary>Gets the Variant of an icon that points to what the user can act on, drawn in the accent text color.</summary>
    public static StyleVariant Accent { get; } = new("accent");

    /// <summary>Gets the Variant of an icon that warns of an error or of something destructive, drawn in the danger text color.</summary>
    public static StyleVariant Danger { get; } = new("danger");

    /// <summary>Gets the Variant of an icon that confirms that something went well, drawn in the success text color.</summary>
    public static StyleVariant Success { get; } = new("success");

    /// <summary>Gets the Variant of an icon that asks for attention, drawn in the warning text color.</summary>
    public static StyleVariant Warning { get; } = new("warning");
}
