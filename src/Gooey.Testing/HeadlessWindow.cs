using System.Runtime.Versioning;
using Gooey.Commands;
using Gooey.Diagnostics;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;

namespace Gooey.Testing;

/// <summary>A Gooey window with no visible operating system window, whose frames run only when a test asks for them.</summary>
/// <remarks>
/// <para>
/// A headless window is the main seam for testing Gooey: a test changes the window, calls <see cref="RenderFrames"/>,
/// then asserts on the <see cref="Timeline"/>, on what a <see cref="RecordingGpuBackend"/> recorded, or on the pixels
/// of <see cref="Capture"/>.
/// </para>
/// <para>
/// <see cref="OpenOnWarp"/> renders through the real Direct3D 12 backend on the WARP software adapter, so tests get
/// the same pixels on every machine, including CI runners without a GPU. No window is shown: the backend renders into
/// an offscreen texture.
/// </para>
/// <para>
/// The thread that creates a headless window is its UI thread; change it and call <see cref="RenderFrames"/> there.
/// </para>
/// <para>
/// To test timed behavior, pause the window's <see cref="Window.AnimationClock"/> and step it, or pass a
/// <see cref="ManualTimeProvider"/>; <see cref="RenderFrames"/> then runs the wake-ups that are due.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200));
/// headless.Window.Background = Color.Black;
/// headless.RenderFrames();
/// Debug.Assert(headless.Timeline.FramesPresented == 1);
/// </code>
/// </example>
public sealed partial class HeadlessWindow : IDisposable
{
    /// <summary>Creates a headless window that renders with a GPU backend, and requests its first frame.</summary>
    /// <param name="gpu">The GPU backend, such as a <see cref="RecordingGpuBackend"/> or the Direct3D 12 backend on WARP.</param>
    /// <param name="size">The client size, in physical pixels.</param>
    /// <param name="environment">The values the test provides to every Component in the window, or <see langword="null"/> for none.</param>
    /// <param name="time">The time source of the platform and of the window's Animation Clock, such as a <see cref="ManualTimeProvider"/>, or <see langword="null"/> for that of the system.</param>
    /// <param name="flightRecorder">How the window saves the frames that led up to a missed frame, or <see langword="null"/> for none.</param>
    public HeadlessWindow(IGpuBackend gpu, PixelSize size, EnvironmentValues? environment = null, TimeProvider? time = null, FlightRecorderOptions? flightRecorder = null)
    {
        ArgumentNullException.ThrowIfNull(gpu);

        Gpu = gpu;
        Platform = new() { Time = time ?? TimeProvider.System };
        Window = new Window(Platform, gpu, new WindowOptions("Gooey headless window", size) { Environment = environment ?? EnvironmentValues.Empty, FlightRecorder = flightRecorder });
    }

    /// <summary>Opens a headless window that renders through Direct3D 12 on the WARP software adapter, as CI runners without a GPU do.</summary>
    /// <param name="size">The client size, in physical pixels.</param>
    /// <param name="environment">The values the test provides to every Component in the window, or <see langword="null"/> for none.</param>
    /// <param name="time">The time source of the platform and of the window's Animation Clock, or <see langword="null"/> for that of the system.</param>
    /// <returns>The new window, with its first frame requested.</returns>
    [SupportedOSPlatform("windows10.0.19045")]
    public static HeadlessWindow OpenOnWarp(PixelSize size, EnvironmentValues? environment = null, TimeProvider? time = null) =>
        new(new Direct3D12Backend { UseWarp = true }, size, environment, time);

    /// <summary>Gets the platform that runs the window's frames.</summary>
    public HeadlessPlatform Platform { get; }

    /// <summary>Gets the GPU backend the window renders with.</summary>
    public IGpuBackend Gpu { get; }

    /// <summary>Gets the Gooey window.</summary>
    public Window Window { get; }

    /// <summary>Gets the record of the frames the window presented.</summary>
    public FrameTimeline Timeline => Window.Timeline;

    /// <summary>Runs the frame the window requested, if any, or whose wake-up is due, and waits until the render thread has presented it.</summary>
    /// <exception cref="Exception">The render thread failed; the exception is the one it threw.</exception>
    public void RenderFrames()
    {
        Platform.RunPendingFrames();
        Window.Flush();
    }

    /// <inheritdoc cref="HeadlessPlatform.SendPointer"/>
    /// <remarks>
    /// <para>
    /// The window hit-tests against the last frame it presented, as it does for a user, so call <see cref="RenderFrames"/>
    /// first when the test changed Elements. Read the result in <see cref="Gooey.Window.PointerTarget"/>.
    /// </para>
    /// </remarks>
    public void SendPointer(PointerEventKind kind, Point position, PointerButtons button = PointerButtons.Primary, PointerDevice device = PointerDevice.Mouse, KeyModifiers modifiers = KeyModifiers.None, int pointerId = 0) =>
        Platform.SendPointer(kind, position, button, device, modifiers, pointerId);

    /// <inheritdoc cref="HeadlessPlatform.SendWheel"/>
    public void SendWheel(Point position, float deltaX, float deltaY, KeyModifiers modifiers = KeyModifiers.None, PointerDevice device = PointerDevice.Mouse, bool isPrecise = false) =>
        Platform.SendWheel(position, deltaX, deltaY, modifiers, device, isPrecise);

    /// <summary>Copies the pixels of the last frame the window presented.</summary>
    /// <returns>A copy of the frame's pixels.</returns>
    /// <exception cref="InvalidOperationException">The GPU backend cannot read back pixels, such as a <see cref="RecordingGpuBackend"/>, or no frame was presented yet.</exception>
    public FrameImage Capture()
    {
        if (Gpu is not IFrameCapture capture)
            throw new InvalidOperationException($"The GPU backend {Gpu.GetType().Name} cannot read back pixels; use the Direct3D 12 backend on WARP.");

        return capture.CaptureLastFrame();
    }

    /// <inheritdoc/>
    public void Dispose() => Window.Dispose();
}
