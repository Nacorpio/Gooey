using Gooey.Commands;
using Gooey.Input;

namespace Gooey.Testing;

public sealed partial class HeadlessWindow
{
    /// <inheritdoc cref="HeadlessPlatform.SendKey"/>
    public void SendKey(Key key, KeyEventKind kind = KeyEventKind.Down, KeyModifiers modifiers = KeyModifiers.None, bool isRepeat = false) =>
        Platform.SendKey(key, kind, modifiers, isRepeat);

    /// <inheritdoc cref="HeadlessPlatform.PressKey"/>
    public void PressKey(Key key, KeyModifiers modifiers = KeyModifiers.None) => Platform.PressKey(key, modifiers);

    /// <inheritdoc cref="HeadlessPlatform.SetActive"/>
    public void SetActive(bool isActive) => Platform.SetActive(isActive);

    /// <inheritdoc cref="HeadlessPlatform.SendText"/>
    public void SendText(ReadOnlySpan<char> text, KeyModifiers modifiers = KeyModifiers.None) => Platform.SendText(text, modifiers);
}
