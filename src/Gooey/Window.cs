using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Rendering;

namespace Gooey;

/// <summary>A window that presents a frame only when something in it changes, and renders on its own thread.</summary>
/// <remarks>
/// <para>
/// A window draws in the On Demand Render Mode (ADR-0007): an idle window presents no frames, and a change, such as a
/// new <see cref="Background"/> or a new size, presents one frame however many changes happen before it runs.
/// </para>
/// <para>
/// The thread that creates the window is its UI thread. At each frame the UI thread builds an immutable
/// <see cref="FramePacket"/> and hands it to the window's render thread, which records and presents it (ADR-0024).
/// The UI thread never touches GPU objects. If the render thread is still busy when the next packet is ready, the
/// newer packet replaces the older one, so the render thread always draws the latest state.
/// </para>
/// <para>
/// The <see cref="Timeline"/> counts presented frames and records what each cost on both threads.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var platform = new Win32Platform();
/// using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Hello", new PixelSize(800, 600)));
/// window.Background = new Color(0.1f, 0.4f, 0.8f);
/// platform.Run();
/// </code>
/// </example>
public sealed class Window : IDisposable
{
    /// <summary>The platform, which waits for the render thread without blocking messages the operating system sends.</summary>
    private readonly IPlatform _platform;

    /// <summary>The operating system window.</summary>
    private readonly IPlatformWindow _platformWindow;

    /// <summary>The GPU backend the render thread creates its surface with.</summary>
    private readonly IGpuBackend _gpu;

    /// <summary>The native object the render thread presents into.</summary>
    private readonly NativeSurface _nativeSurface;

    /// <summary>The managed ID of the UI thread.</summary>
    private readonly int _uiThreadId;

    /// <summary>The render thread.</summary>
    private readonly Thread _renderThread;

    /// <summary>Whether the window created <see cref="FrameQueue"/>, and removes it from the UI thread when disposed.</summary>
    private readonly bool _ownsFrameQueue;

    /// <summary>Guards the hand-over between the threads; the render thread waits on it for packets.</summary>
    private readonly object _gate = new();

    /// <summary>Signaled by the render thread after each frame it presents, and when it ends.</summary>
    private readonly AutoResetEvent _frameDone = new(false);

    /// <summary>The packet waiting for the render thread. Guarded by <see cref="_gate"/>.</summary>
    private FramePacket _pendingPacket;

    /// <summary>What the UI thread spent on <see cref="_pendingPacket"/>. Guarded by <see cref="_gate"/>.</summary>
    private UiFrameCost _pendingCost;

    /// <summary>Whether <see cref="_pendingPacket"/> waits for the render thread. Guarded by <see cref="_gate"/>.</summary>
    private bool _hasPendingPacket;

    /// <summary>The number of the last frame handed to the render thread. Guarded by <see cref="_gate"/>.</summary>
    private long _lastHandedOver;

    /// <summary>The number of the last frame the render thread presented. Guarded by <see cref="_gate"/>.</summary>
    private long _lastPresented;

    /// <summary>Whether the render thread was asked to stop. Guarded by <see cref="_gate"/>.</summary>
    private bool _stopping;

    /// <summary>Whether the render thread has ended. Guarded by <see cref="_gate"/>.</summary>
    private bool _renderThreadEnded;

    /// <summary>The failure that ended the render thread, if any. Guarded by <see cref="_gate"/>.</summary>
    private ExceptionDispatchInfo? _renderError;

    /// <summary>The size of the client area, as the UI thread last saw it.</summary>
    private PixelSize _size;

    /// <summary>Whether something changed since the last frame.</summary>
    private bool _invalid;

    /// <summary>The number of the last frame the UI thread built.</summary>
    private long _frameNumber;

    /// <summary>
    /// The draw list buffers. One may be drawn by the render thread, one may wait in <see cref="_pendingPacket"/>, and
    /// the UI thread builds the next frame into the third, so no frame ever writes into a buffer another thread reads.
    /// </summary>
    private readonly Quad[][] _quadBuffers = [[], [], []];

    /// <summary>The index of the draw list buffer the render thread is drawing, or <c>-1</c>. Guarded by <see cref="_gate"/>.</summary>
    private int _renderingBuffer = -1;

    /// <summary>The index of the draw list buffer of <see cref="_pendingPacket"/>, or <c>-1</c>. Guarded by <see cref="_gate"/>.</summary>
    private int _pendingBuffer = -1;

    /// <summary>Creates and shows a window, starts its render thread, and requests its first frame.</summary>
    /// <param name="platform">The platform that creates the operating system window.</param>
    /// <param name="gpu">The GPU backend that renders the window.</param>
    /// <param name="options">The title and client size of the window.</param>
    public Window(IPlatform platform, IGpuBackend gpu, WindowOptions options)
    {
        ArgumentNullException.ThrowIfNull(platform);
        ArgumentNullException.ThrowIfNull(gpu);
        ArgumentNullException.ThrowIfNull(options);

        _platform = platform;
        _gpu = gpu;
        _uiThreadId = Environment.CurrentManagedThreadId;
        _ownsFrameQueue = FrameQueue.Current is null;
        FrameQueue = FrameQueue.Current ?? new FrameQueue();
        _platformWindow = platform.CreateWindow(options, new Events(this));
        _size = _platformWindow.ClientSize;
        _nativeSurface = _platformWindow.Surface;

        var initialSize = _size;
        _renderThread = new Thread(() => RenderLoop(initialSize)) { IsBackground = true, Name = "Gooey render thread" };
        _platformWindow.Show();
        _renderThread.Start();

        Invalidate();
    }

    /// <summary>Gets or sets the color the window is cleared to. The default is <see cref="Color.White"/>.</summary>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public Color Background
    {
        get;
        set
        {
            VerifyUiThread();
            if (field == value)
                return;

            field = value;
            Invalidate();
        }
    } = Color.White;

    /// <summary>Gets the size of the client area, in physical pixels.</summary>
    public PixelSize Size => _size;

    /// <summary>Gets whether the window has closed.</summary>
    public bool IsClosed { get; private set; }

    /// <summary>Gets the Frame Queue the window drains at the start of each frame.</summary>
    /// <remarks>
    /// <para>
    /// The window uses the Frame Queue its UI thread already has, or creates one when there is none. Signals created on
    /// the UI thread after the window opened queue their writes from other threads here.
    /// </para>
    /// </remarks>
    public FrameQueue FrameQueue { get; }

    /// <summary>Gets the record of the frames this window presented.</summary>
    public FrameTimeline Timeline { get; } = new();

    /// <summary>Gets the Elements of the window.</summary>
    internal ElementStore Elements { get; } = new();

    /// <summary>Adds a filled rectangle with rounded corners, drawn over the background and over Boxes added before it.</summary>
    /// <param name="bounds">The rectangle, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels, where <c>0</c> draws square corners.</param>
    /// <returns>A handle that reads and changes the new Box.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f)
    {
        VerifyCornerRadius(cornerRadius, nameof(cornerRadius));
        VerifyUiThread();

        var id = Elements.Add(bounds, fill, cornerRadius);
        ReserveQuads(Elements.Count);
        Invalidate();

        return new Box(this, id);
    }

    /// <summary>Changes one value of an Element, and presents a frame if the value is new.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="slot">The value in the Element store.</param>
    /// <param name="value">The new value.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void SetElement<T>(ref T slot, T value)
        where T : IEquatable<T>
    {
        VerifyUiThread();

        if (slot.Equals(value))
            return;

        slot = value;
        Invalidate();
    }

    /// <summary>Throws unless a corner radius is zero or more.</summary>
    /// <param name="cornerRadius">The corner radius, in physical pixels.</param>
    /// <param name="name">The name of the argument that holds it.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    internal static void VerifyCornerRadius(float cornerRadius, string name)
    {
        if (!(cornerRadius >= 0f))
            throw new ArgumentOutOfRangeException(name, cornerRadius, "The corner radius must be zero or more.");
    }

    /// <summary>Grows every draw list buffer to hold a number of quads, so frames allocate nothing once the Elements exist.</summary>
    /// <param name="count">The number of quads.</param>
    private void ReserveQuads(int count)
    {
        // A buffer may be in use by the render thread; replacing it leaves that thread its own reference to the old array.
        for (var i = 0; i < _quadBuffers.Length; i++)
        {
            if (_quadBuffers[i].Length < count)
                _quadBuffers[i] = new Quad[Math.Max(count, _quadBuffers[i].Length * 2)];
        }
    }

    /// <summary>Marks the window as changed, so it presents one frame soon.</summary>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Invalidate()
    {
        VerifyUiThread();
        if (_invalid || IsClosed)
            return;

        _invalid = true;
        _platformWindow.RequestFrame();
    }

    /// <summary>Changes the size of the client area.</summary>
    /// <param name="size">The new client size, in physical pixels.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Resize(PixelSize size)
    {
        VerifyUiThread();

        _platformWindow.Resize(size);
    }

    /// <summary>Waits until the render thread has presented every frame packet handed to it.</summary>
    /// <exception cref="Exception">The render thread failed; the exception is the one it threw.</exception>
    public void Flush()
    {
        while (true)
        {
            lock (_gate)
            {
                if (_lastPresented >= _lastHandedOver || _renderThreadEnded)
                {
                    _renderError?.Throw();

                    return;
                }
            }

            _platform.Wait(_frameDone);
        }
    }

    /// <summary>Closes the window and stops its render thread.</summary>
    public void Close()
    {
        VerifyUiThread();

        _platformWindow.Close();
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!IsClosed)
            _platformWindow.Close();

        _platformWindow.Dispose();
        _frameDone.Dispose();

        if (_ownsFrameQueue)
            FrameQueue.Dispose();
    }

    /// <summary>Applies the Signal writes queued since the last frame, then builds the frame packet on the UI thread and hands it to the render thread.</summary>
    private void RunFrame()
    {
        if (IsClosed)
            return;

        FrameQueue.Drain();
        if (!_invalid)
            return;

        var startTime = Stopwatch.GetTimestamp();
        var startBytes = GC.GetAllocatedBytesForCurrentThread();

        _invalid = false;
        int buffer;
        lock (_gate)
            buffer = FreeQuadBuffer();

        var quads = BuildQuads(buffer);
        var packet = new FramePacket(++_frameNumber, _size, Background, quads);
        var cost = new UiFrameCost(Stopwatch.GetElapsedTime(startTime), GC.GetAllocatedBytesForCurrentThread() - startBytes);

        lock (_gate)
        {
            _pendingPacket = packet;
            _pendingCost = cost;
            _pendingBuffer = buffer;
            _hasPendingPacket = true;
            _lastHandedOver = packet.FrameNumber;
            Monitor.PulseAll(_gate);
        }
    }

    /// <summary>Picks the draw list buffer that neither the render thread nor the waiting packet uses.</summary>
    /// <returns>The index of a buffer in <see cref="_quadBuffers"/> that the UI thread may overwrite.</returns>
    /// <remarks>Call it while holding <see cref="_gate"/>.</remarks>
    private int FreeQuadBuffer()
    {
        for (var i = 0; i < _quadBuffers.Length; i++)
        {
            if (i != _renderingBuffer && i != _pendingBuffer)
                return i;
        }

        throw new InvalidOperationException("Every draw list buffer is in use, which three buffers rule out.");
    }

    /// <summary>Writes the draw list of every Element into a buffer that <see cref="ReserveQuads"/> has sized.</summary>
    /// <param name="buffer">The index of the buffer in <see cref="_quadBuffers"/>.</param>
    /// <returns>The draw list, back to front.</returns>
    private ReadOnlyMemory<Quad> BuildQuads(int buffer)
    {
        var quads = _quadBuffers[buffer];
        Elements.WriteQuads(quads);

        return new ReadOnlyMemory<Quad>(quads, 0, Elements.Count);
    }

    /// <summary>Applies a new client size on the UI thread.</summary>
    /// <param name="size">The new client size.</param>
    private void OnResized(PixelSize size)
    {
        // A minimized window has no area, and a swap chain cannot have none, so the last frame stays until it is restored.
        if (size.IsEmpty || size == _size)
            return;

        _size = size;
        Invalidate();
    }

    /// <summary>Stops the render thread once the operating system window has closed.</summary>
    private void OnClosed()
    {
        if (IsClosed)
            return;

        IsClosed = true;

        lock (_gate)
        {
            _stopping = true;
            Monitor.PulseAll(_gate);
        }

        // Releasing a swap chain can send messages to this thread, so a plain Join could deadlock until the surface is gone.
        while (!HasRenderThreadEnded())
            _platform.Wait(_frameDone);

        _renderThread.Join();
    }

    /// <summary>Gets whether the render thread has released its surface and ended its loop.</summary>
    /// <returns><see langword="true"/> once the render thread no longer touches GPU objects.</returns>
    private bool HasRenderThreadEnded()
    {
        lock (_gate)
            return _renderThreadEnded;
    }

    /// <summary>Creates the GPU surface, then records and presents each frame packet until the window closes.</summary>
    /// <param name="initialSize">The size of the client area when the window opened.</param>
    private void RenderLoop(PixelSize initialSize)
    {
        IGpuSurface? surface = null;
        try
        {
            surface = _gpu.CreateSurface(_nativeSurface, initialSize);

            while (TryTakePacket(out var packet, out var uiCost))
            {
                surface.WaitUntilReady();

                var startTime = Stopwatch.GetTimestamp();
                var startBytes = GC.GetAllocatedBytesForCurrentThread();

                surface.Render(packet);

                var presentedTimestamp = Stopwatch.GetTimestamp();
                var renderTime = Stopwatch.GetElapsedTime(startTime, presentedTimestamp);
                var renderBytes = GC.GetAllocatedBytesForCurrentThread() - startBytes;
                Timeline.Add(new FrameRecord(packet.FrameNumber, uiCost.Time, uiCost.AllocatedBytes, renderTime, renderBytes, presentedTimestamp));

                lock (_gate)
                {
                    _lastPresented = Math.Max(_lastPresented, packet.FrameNumber);
                    _renderingBuffer = -1;
                }

                _frameDone.Set();
            }
        }
        catch (Exception exception)
        {
            KeepRenderError(exception);
        }
        finally
        {
            try
            {
                surface?.Dispose();
            }
            catch (Exception exception)
            {
                KeepRenderError(exception);
            }

            lock (_gate)
                _renderThreadEnded = true;

            _frameDone.Set();
        }
    }

    /// <summary>Keeps the first failure of the render thread, for <see cref="Flush"/> to rethrow.</summary>
    /// <param name="exception">The failure.</param>
    private void KeepRenderError(Exception exception)
    {
        lock (_gate)
            _renderError ??= ExceptionDispatchInfo.Capture(exception);
    }

    /// <summary>Waits on the render thread for the next frame packet.</summary>
    /// <param name="packet">The packet to draw.</param>
    /// <param name="cost">What the UI thread spent on the packet.</param>
    /// <returns><see langword="true"/> when there is a packet to draw; <see langword="false"/> when the window closed.</returns>
    private bool TryTakePacket(out FramePacket packet, out UiFrameCost cost)
    {
        lock (_gate)
        {
            while (!_hasPendingPacket && !_stopping)
                Monitor.Wait(_gate);

            packet = _pendingPacket;
            cost = _pendingCost;
            if (_stopping)
                return false;

            _hasPendingPacket = false;
            _renderingBuffer = _pendingBuffer;
            _pendingBuffer = -1;

            return true;
        }
    }

    /// <summary>Throws unless the caller is on the UI thread.</summary>
    /// <exception cref="InvalidOperationException">The caller is on another thread.</exception>
    private void VerifyUiThread()
    {
        if (Environment.CurrentManagedThreadId != _uiThreadId)
            throw new InvalidOperationException("A window may only be changed on the thread that created it.");
    }

    /// <summary>What the UI thread spent building one frame packet.</summary>
    /// <param name="Time">The time spent.</param>
    /// <param name="AllocatedBytes">The bytes allocated.</param>
    private readonly record struct UiFrameCost(TimeSpan Time, long AllocatedBytes);

    /// <summary>Forwards the events of the operating system window to the window on the UI thread.</summary>
    /// <param name="owner">The window that receives the events.</param>
    private sealed class Events(Window owner) : IPlatformWindowEvents
    {
        /// <inheritdoc/>
        public void OnResized(PixelSize size) => owner.OnResized(size);

        /// <inheritdoc/>
        public void OnFrameRequested() => owner.RunFrame();

        /// <inheritdoc/>
        public void OnClosed() => owner.OnClosed();
    }
}
