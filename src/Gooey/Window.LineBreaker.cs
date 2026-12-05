namespace Gooey;

/// <content>Line breaking.</content>
public sealed partial class Window
{
    /// <summary>Gets or sets where the lines of Texts may end. The default is <see cref="UnicodeLineBreaker.Default"/>.</summary>
    /// <remarks>Setting another Strategy shapes every Text of the window again and presents one frame.</remarks>
    /// <exception cref="ArgumentNullException">The property is set to <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public ILineBreaker LineBreaker
    {
        get => _shaper.LineBreaker;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            VerifyUiThread();
            if (ReferenceEquals(value, _shaper.LineBreaker))
                return;

            _shaper.LineBreaker = value;
            Elements.MarkEveryTextForShaping();
            Changed(ElementId.Root, InvalidationReason.Requested);
        }
    }
}
