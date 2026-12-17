using Gooey;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>A window over a recording backend and fake fonts, which also runs where Windows fonts do not exist.</summary>
public sealed class FakeFontScene : IDisposable
{
    /// <summary>The platform of the window.</summary>
    private readonly HeadlessPlatform _platform;

    /// <summary>Opens a window, of 64 by 48 pixels unless a size is given.</summary>
    /// <param name="gpu">The backend the window renders with.</param>
    /// <param name="environment">The values the app provides to the window, or <see langword="null"/> for none.</param>
    /// <param name="flightRecorder">How the window saves the frames that led up to a missed frame, or <see langword="null"/> for none.</param>
    /// <param name="time">The time source of the platform, or <see langword="null"/> for the system's.</param>
    /// <param name="size">The client size of the window, or <see langword="null"/> for 64 by 48 pixels.</param>
    public FakeFontScene(RecordingGpuBackend gpu, EnvironmentValues? environment = null, Gooey.Diagnostics.FlightRecorderOptions? flightRecorder = null, TimeProvider? time = null, PixelSize? size = null)
    {
        _platform = new HeadlessPlatform { Time = time ?? TimeProvider.System, Fonts = new FakeFontSystem().Install("Fake", static _ => true, 600, 800, 200).Install("Fake Bold", static _ => true, 700, 800, 200), PictureDecoder = new NoPictures() };
        Window = new Window(_platform, gpu, new WindowOptions("Scene", size ?? new PixelSize(64, 48)) { Environment = environment ?? EnvironmentValues.Empty, FlightRecorder = flightRecorder });
    }

    /// <summary>Gets the shape of the cursor the window set last.</summary>
    public Gooey.Input.CursorShape Cursor => _platform.Cursor;

    /// <summary>Gives the window an Input Event, as the platform does.</summary>
    /// <param name="input">The Input Event.</param>
    public void Send(in Gooey.Input.InputEvent input) => _platform.SendInput(input);

    /// <inheritdoc cref="HeadlessPlatform.SendPointer"/>
    public void SendPointer(Gooey.Input.PointerEventKind kind, Point position, Gooey.Input.PointerButtons button = Gooey.Input.PointerButtons.Primary, Gooey.Input.PointerDevice device = Gooey.Input.PointerDevice.Mouse, int pointerId = 0) =>
        _platform.SendPointer(kind, position, button, device, Gooey.Commands.KeyModifiers.None, pointerId);

    /// <inheritdoc cref="HeadlessPlatform.SendWheel"/>
    public void SendWheel(Point position, float deltaX, float deltaY, Gooey.Commands.KeyModifiers modifiers = Gooey.Commands.KeyModifiers.None, Gooey.Input.PointerDevice device = Gooey.Input.PointerDevice.Mouse) =>
        _platform.SendWheel(position, deltaX, deltaY, modifiers, device);

    /// <inheritdoc cref="HeadlessPlatform.SendKey"/>
    public void SendKey(Gooey.Input.Key key, Gooey.Input.KeyEventKind kind = Gooey.Input.KeyEventKind.Down, Gooey.Commands.KeyModifiers modifiers = Gooey.Commands.KeyModifiers.None, bool isRepeat = false) =>
        _platform.SendKey(key, kind, modifiers, isRepeat);

    /// <inheritdoc cref="HeadlessPlatform.PressKey"/>
    public void PressKey(Gooey.Input.Key key, Gooey.Commands.KeyModifiers modifiers = Gooey.Commands.KeyModifiers.None) => _platform.PressKey(key, modifiers);

    /// <inheritdoc cref="HeadlessPlatform.SendText"/>
    public void SendText(ReadOnlySpan<char> text, Gooey.Commands.KeyModifiers modifiers = Gooey.Commands.KeyModifiers.None) => _platform.SendText(text, modifiers);

    /// <inheritdoc cref="HeadlessPlatform.SetActive"/>
    public void SetActive(bool isActive) => _platform.SetActive(isActive);

    /// <summary>Gets the window.</summary>
    public Window Window { get; }

    /// <inheritdoc cref="HeadlessPlatform.RunPendingFrames"/>
    public void RunPendingFrames() => _platform.RunPendingFrames();

    /// <summary>Runs the requested frame and waits until it is presented.</summary>
    public void RenderFrames()
    {
        _platform.RunPendingFrames();
        Window.Flush();
    }

    /// <inheritdoc/>
    public void Dispose() => Window.Dispose();

    /// <summary>A decoder for platforms without one, which these tests do not need.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }
}
