namespace Gooey;

/// <content>Text properties that inherit down the tree.</content>
public sealed partial class Window
{
    /// <summary>Sets or clears the font an Element sets for the Texts below it.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="font">The font, or <see langword="null"/> to set none.</param>
    /// <exception cref="ArgumentException">The family of <paramref name="font"/> is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of <paramref name="font"/> is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetInheritedFont(ElementId id, Font? font)
    {
        VerifyUiThread();
        Elements.VerifyAlive(id);

        var face = font is { } value ? FindFace(value, nameof(font)) : null;
        if (Elements.SetTextFont(id, font, face))
            RequestFrame();
    }

    /// <summary>Sets or clears the text color an Element sets for the Texts below it.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="color">The color, or <see langword="null"/> to set none.</param>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal void SetInheritedColor(ElementId id, Color? color)
    {
        VerifyUiThread();

        if (Elements.SetTextColor(id, color))
            RequestFrame();
    }

    /// <summary>Changes the color of a Text to one of its own.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="color">The color.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void SetTextColor(ElementId id, Color color)
    {
        VerifyUiThread();

        Elements.KeepColor(id);
        SetElement(id, ref Elements.Fill(id), color);
    }

    /// <summary>Makes a Text take its font from the Elements above it again.</summary>
    /// <param name="id">The Text.</param>
    /// <exception cref="InvalidOperationException">No Element above the Text sets a font, or the method is called from a thread other than the UI thread.</exception>
    internal void ResetTextFont(ElementId id)
    {
        VerifyUiThread();

        if (Elements.ResetFont(id))
            RequestFrame();
    }

    /// <summary>Makes a Text take its color from the Elements above it again.</summary>
    /// <param name="id">The Text.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void ResetTextColor(ElementId id)
    {
        VerifyUiThread();

        if (Elements.ResetColor(id))
            RequestFrame();
    }

    /// <summary>Adds a Text that takes its font and color from the Elements above it.</summary>
    /// <param name="parent">The parent.</param>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the parent.</param>
    /// <param name="content">The text.</param>
    /// <returns>A handle that reads and changes the new Text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">No Element above the new Text sets a font, the parent was removed, or the method is called from a thread other than the UI thread.</exception>
    internal Text AddInheritingTextTo(ElementId parent, Point origin, string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        VerifyUiThread();
        Elements.VerifyAlive(parent);
        if (!Elements.TryFindFont(parent, out var font, out var face))
            throw new InvalidOperationException("No Element above the Text sets TextFont. Set TextFont on the Element or the window, or give the Text a font.");

        var id = Elements.AddText(parent, origin, content, font, face, Elements.FindColor(parent));
        Elements.InheritFontAndColor(id);
        ReserveDrawLists();
        Changed(id, InvalidationReason.ElementAdded);

        return new Text(this, id);
    }
}
