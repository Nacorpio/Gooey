namespace Gooey;

/// <content>Font fallback.</content>
public sealed partial class Window
{
    /// <summary>Gets or sets which fonts draw the characters the font of a Text lacks, and its emoji. The default is <see cref="FontFallbackChain.Default"/>.</summary>
    /// <remarks>Setting another strategy reshapes every Text of the window and presents one frame.</remarks>
    /// <exception cref="ArgumentNullException">The property is set to <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public IFontFallbackStrategy FontFallback
    {
        get => _shaper.Fallback;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            VerifyUiThread();
            if (ReferenceEquals(value, _shaper.Fallback))
                return;

            _shaper.Fallback = value;
            Elements.MarkEveryTextForShaping();
            Changed(ElementId.Root, InvalidationReason.Requested);
        }
    }
}
