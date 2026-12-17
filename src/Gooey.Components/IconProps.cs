namespace Gooey.Components;

/// <summary>The values a caller gives an <see cref="Icon"/>.</summary>
/// <remarks>
/// <para>
/// An Icon draws the glyph of an icon name, or any Element the caller puts in its Slot instead. It is decorative unless
/// it has a <see cref="Label"/>: a Label makes it an image with that name in the Automation Tree, so use one for an
/// icon that carries meaning alone, and none for an icon that sits beside text that says the same.
/// </para>
/// <para>
/// The props are read once, when the Icon is mounted.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var warning = window.Mount(Icon.Create, new IconProps("triangle-alert") { Variant = IconVariants.Warning, Label = "Warning" });
/// var custom = window.Mount(Icon.Create, IconProps.FromContent(static slot => slot.AddBox(new Rect(0f, 0f, 16f, 16f), Color.White)));
/// </code>
/// </example>
/// <param name="Name">The name of the icon in the icon set, such as <c>check</c>. It is not looked up when <see cref="Content"/> is set.</param>
public sealed record IconProps(string Name)
{
    /// <summary>Gets what fills the Slot in place of the glyph, which receives the Element of the Slot, or <see langword="null"/> to draw the glyph of <see cref="Name"/>. The default is <see langword="null"/>.</summary>
    /// <remarks>It runs while the Icon is mounted, and adds any Element to the Slot, such as an <c>Image</c>.</remarks>
    public Action<Element>? Content { get; init; }

    /// <summary>Gets the Style Variant of the glyph, which sets its color. The default is <see cref="StyleVariant.Default"/>, the text color.</summary>
    public StyleVariant Variant { get; init; }

    /// <summary>Gets the width and height of the Slot, and the em size of the glyph, in logical pixels, or <see langword="null"/> for <c>size.icon</c>. The default is <see langword="null"/>.</summary>
    public float? Size { get; init; }

    /// <summary>Gets the name that screen readers and Agents hear, or <see langword="null"/> for a decorative icon that is not announced. The default is <see langword="null"/>.</summary>
    public string? Label { get; init; }

    /// <summary>Gets what the Icon declares for the Automation Tree: an image with its <see cref="Label"/>, or nothing for a decorative icon.</summary>
    public AutomationDeclaration Automation => Label is null ? default : new(AutomationRole.Image, Label, AutomationStates.None);

    /// <summary>Makes the props of an Icon whose Slot holds an Element of the caller, with no glyph.</summary>
    /// <param name="content">Adds the Element to the Slot, which it receives.</param>
    /// <returns>The props.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    public static IconProps FromContent(Action<Element> content)
    {
        ArgumentNullException.ThrowIfNull(content);

        return new IconProps(string.Empty) { Content = content };
    }
}
