using System.Diagnostics;
using System.Runtime.ExceptionServices;
using Gooey.Diagnostics;
using Gooey.Input;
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
/// Each frame packet carries its Damage: the regions that differ from the frame before, so a backend redraws only
/// those. Changing, adding, removing or reordering an Element damages the pixels it covered before and covers after,
/// and moving one does so for every Element below it too; a resize, a new <see cref="Background"/> or <see cref="Invalidate"/> damages everything. The
/// <see cref="DamageStrategy"/> decides how regions are merged.
/// </para>
/// <para>
/// Elements stand where they are put, unless the window or their parent has a <see cref="Layout"/>. Before a frame, the
/// window lays out what changes affect, with the client size as the size of the window.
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
public sealed partial class Window : IDisposable
{
    /// <summary>The <see cref="Id"/> given to the window created last.</summary>
    private static long _lastId;

    /// <summary>The platform, which waits for the render thread without blocking messages the operating system sends.</summary>
    private readonly IPlatform _platform;

    /// <summary>The operating system window.</summary>
    private readonly IPlatformWindow _platformWindow;

    /// <summary>The fonts Text Elements are found and shaped with.</summary>
    private readonly IFontSystem _fonts;

    /// <summary>Shapes Text Elements, with fallback fonts where their own lack characters.</summary>
    private readonly TextShaper _shaper;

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

    /// <summary>The timestamp of the oldest Input Event received since the last frame was built, or <c>0</c> when none waits for a frame.</summary>
    private long _oldestInput;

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
    private readonly DrawListBuffer[] _drawLists = [new(), new(), new()];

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

        // Loading the GPU driver is most of the time a window takes to open, so it starts before anything else.
        gpu.Prepare();

        Elements = new() { WindowId = Id };
        _platform = platform;
        _fonts = platform.Fonts;
        _shaper = new TextShaper(_fonts);
        _gpu = gpu;
        _uiThreadId = System.Environment.CurrentManagedThreadId;
        _ownsFrameQueue = FrameQueue.Current is null;
        FrameQueue = FrameQueue.Current ?? new FrameQueue();
        AnimationClock = new AnimationClock(this, platform.Time);
        Environment = CreateEnvironment(options.Environment);
        Elements.SetEnvironment(ElementId.Root, Environment);
        Elements.PictureChanged = OnPictureChanged;
        _platformWindow = platform.CreateWindow(options, new Events(this));
        if (options.FlightRecorder is { } flight)
            FlightRecorder = new Diagnostics.FlightRecorder(Timeline, flight);
        _size = _platformWindow.ClientSize;
        Elements.ResizeRoot(_size);
        _nativeSurface = _platformWindow.Surface;
        FrameQueue.WriteWaiting += _platformWindow.RequestFrame;

        var initialSize = _size;
        _renderThread = new Thread(() => RenderLoop(initialSize)) { IsBackground = true, Name = "Gooey render thread" };
        ReserveDamage();
        StartHotReload();
        _platformWindow.Show();
        _renderThread.Start();

        RequestFrame();
    }

    /// <summary>Gets the identifier of the window, unique in the process, which Invalidation Causes refer to.</summary>
    public long Id { get; } = Interlocked.Increment(ref _lastId);

    /// <summary>Gets or sets how the damaged regions of a frame are merged. The default is <see cref="MergingDamageStrategy.Default"/>.</summary>
    /// <remarks>Setting another strategy presents a frame that redraws everything.</remarks>
    /// <exception cref="ArgumentNullException">The property is set to <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The property is set to a strategy whose <see cref="IDamageStrategy.MaxRegions"/> is less than <c>1</c>.</exception>
    /// <exception cref="InvalidOperationException">The property is set from a thread other than the UI thread.</exception>
    public IDamageStrategy DamageStrategy
    {
        get => Elements.Damage.Strategy;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            VerifyUiThread();
            if (ReferenceEquals(value, Elements.Damage.Strategy))
                return;

            var damage = new DamageRegions(value);
            damage.Resize(_size);
            Elements.Damage = damage;
            ReserveDamage();
            Changed(ElementId.Root, InvalidationReason.Requested);
        }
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
            RedrawEverything(InvalidationReason.BackgroundChanged);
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
    /// the UI thread after the window opened queue their writes from other threads here, and a queued write requests a
    /// frame, so it is applied even while the window is idle.
    /// </para>
    /// </remarks>
    public FrameQueue FrameQueue { get; }

    /// <summary>Gets the record of the frames this window presented.</summary>
    public FrameTimeline Timeline { get; } = new();

    /// <summary>Gets the Flight Recorder that saves the frames that led up to a missed frame, or <see langword="null"/> when <see cref="WindowOptions.FlightRecorder"/> was not set.</summary>
    public Diagnostics.FlightRecorder? FlightRecorder { get; }

    /// <summary>Gets the Elements of the window.</summary>
    internal ElementStore Elements { get; }

    /// <summary>Adds a filled rectangle with rounded corners to the window, drawn over the background and over the Elements added to the window before it and their children.</summary>
    /// <param name="bounds">The rectangle, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels, where <c>0</c> draws square corners.</param>
    /// <returns>A handle that reads and changes the new Box.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public Box AddBox(Rect bounds, Color fill, float cornerRadius = 0f) => AddBoxTo(ElementId.Root, bounds, fill, cornerRadius);

    /// <summary>Adds a Box as the last child of an Element.</summary>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="bounds">The rectangle, in physical pixels from the top-left corner of the parent.</param>
    /// <param name="fill">The fill color.</param>
    /// <param name="cornerRadius">The radius of every corner, in physical pixels.</param>
    /// <returns>A handle to the new Box.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="cornerRadius"/> is negative or not a number.</exception>
    /// <exception cref="InvalidOperationException">The parent was removed, or the method is called from a thread other than the UI thread.</exception>
    internal Box AddBoxTo(ElementId parent, Rect bounds, Color fill, float cornerRadius)
    {
        VerifyCornerRadius(cornerRadius, nameof(cornerRadius));
        VerifyUiThread();

        var id = Elements.AddBox(parent, bounds, fill, cornerRadius);
        ReserveDrawLists();
        Changed(id, InvalidationReason.ElementAdded);

        return new Box(this, id);
    }

    /// <summary>Adds a Text to the window, drawn over the background and over the Elements added to the window before it and their children.</summary>
    /// <remarks>
    /// <para>
    /// The font is found through the operating system at once, and the text is shaped with HarfBuzz before the next frame.
    /// </para>
    /// </remarks>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the client area.</param>
    /// <param name="content">The text.</param>
    /// <param name="font">The font, which must be installed on the operating system.</param>
    /// <param name="color">The text color.</param>
    /// <returns>A handle that reads and changes the new Text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The family of <paramref name="font"/> is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of <paramref name="font"/> is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public Text AddText(Point origin, string content, Font font, Color color) => AddTextTo(ElementId.Root, origin, content, font, color);

    /// <summary>Adds a Text as the last child of an Element.</summary>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="origin">The top-left corner of the Text, in physical pixels from the top-left corner of the parent.</param>
    /// <param name="content">The text.</param>
    /// <param name="font">The font.</param>
    /// <param name="color">The text color.</param>
    /// <returns>A handle to the new Text.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The family of <paramref name="font"/> is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of <paramref name="font"/> is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">The parent was removed, or the method is called from a thread other than the UI thread.</exception>
    internal Text AddTextTo(ElementId parent, Point origin, string content, Font font, Color color)
    {
        ArgumentNullException.ThrowIfNull(content);

        VerifyUiThread();
        Elements.VerifyAlive(parent);
        var face = FindFace(font, nameof(font));

        var id = Elements.AddText(parent, origin, content, font, face, color);
        ReserveDrawLists();
        Changed(id, InvalidationReason.ElementAdded);

        return new Text(this, id);
    }

    /// <summary>Mounts a Component in the window, which runs it once.</summary>
    /// <inheritdoc cref="Element.Mount"/>
    public Element Mount<TProps>(Component<TProps> component, TProps props) => MountIn(ElementId.Root, component, props);

    /// <summary>Runs a Component with a setup that adds its Elements to a parent.</summary>
    /// <typeparam name="TProps">The type of the props.</typeparam>
    /// <param name="parent">The parent, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="component">The Component.</param>
    /// <param name="props">The props it is given.</param>
    /// <param name="environment">The Environment the Component starts with, or <see langword="null"/> for that of the parent.</param>
    /// <returns>The Element the Component built.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="component"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The parent was removed, the Component did not add exactly one Element and return it, or the method is called from a thread other than the UI thread.</exception>
    /// <exception cref="AggregateException">The Component threw, and so did the cleanup of what it had built.</exception>
    internal Element MountIn<TProps>(ElementId parent, Component<TProps> component, TProps props, EnvironmentValues? environment = null)
    {
        ArgumentNullException.ThrowIfNull(component);

        VerifyUiThread();
        Elements.VerifyAlive(parent);

        var start = environment ?? Elements.Environment(parent);
        var setup = new ComponentSetup(this, parent, start);
        var outer = ComponentSetup.Current;
        ComponentSetup.Current = setup;
        try
        {
            if (HotReload.IsSupported)
                Reload!.Enter(setup);

            var element = component(setup, props);
            var root = setup.VerifyRoot(element);
            if (HotReload.IsSupported)
                Reload!.Track(setup, root, new MountRecord<TProps>(component, props, start));

            if (setup.NeedsCleanup)
                Elements.AttachSetup(root, setup);

            return element;
        }
        catch (Exception exception)
        {
            List<Exception>? failures = null;
            setup.Undo(ref failures);
            if (failures is null)
                throw;

            throw new AggregateException("A Component failed, and so did its cleanup.", [exception, .. failures]);
        }
        finally
        {
            setup.Finish();
            ComponentSetup.Current = outer;
        }
    }

    /// <summary>Applies the value of a Signal now and after each change, until an Element is removed.</summary>
    /// <typeparam name="TTarget">The type of the target.</typeparam>
    /// <typeparam name="TValue">The type of the value.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="signal">The Signal.</param>
    /// <param name="target">What <paramref name="apply"/> receives with each value.</param>
    /// <param name="apply">Applies a value.</param>
    /// <returns>The Binding.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="signal"/> or <paramref name="apply"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    internal IDisposable BindTo<TTarget, TValue>(ElementId id, Signal<TValue> signal, TTarget target, Action<TTarget, TValue> apply)
    {
        ArgumentNullException.ThrowIfNull(signal);
        ArgumentNullException.ThrowIfNull(apply);

        VerifyUiThread();
        Elements.VerifyAlive(id);

        apply(target, signal.Value);

        var binding = new Binding<TTarget, TValue>(this, id, target, apply);
        Elements.AttachBinding(binding);
        binding.Subscription = signal.SubscribeUnowned(binding, static (binding, value) => binding.Apply(value));
        ComponentSetup.Current?.Own(binding, binding);

        return binding;
    }

    /// <summary>Unmounts the Components of an Element and below it, removes them all, and presents a frame.</summary>
    /// <param name="id">The Element.</param>
    /// <exception cref="InvalidOperationException">The Element was already removed, or the method is called from a thread other than the UI thread.</exception>
    /// <exception cref="Exception">A cleanup threw. Every other cleanup still ran, and the Elements were removed.</exception>
    internal void RemoveElement(ElementId id)
    {
        VerifyUiThread();
        if (id == ElementId.Root)
            throw new InvalidOperationException("The root of the window cannot be removed.");

        Elements.VerifyAlive(id);

        // Cleanup runs while the Elements still exist. It may mount Components below them or remove them itself, so look again until none are left.
        List<Exception>? failures = null;
        Unmount(id, ref failures);
        if (Elements.IsAlive(id))
        {
            Elements.Remove(id);
            Changed(id, InvalidationReason.ElementRemoved);
        }

        SyncFocus();

        Rethrow(failures);
    }

    /// <summary>Runs the cleanup of the Components of an Element and below it, children before parents.</summary>
    /// <param name="id">The Element, or <see cref="ElementId.Root"/> for every Element.</param>
    /// <param name="failures">Collects the exceptions the cleanup throws.</param>
    private void Unmount(ElementId id, ref List<Exception>? failures)
    {
        while (Elements.IsAlive(id) && Elements.TakeSetups(id) is { } setups)
        {
            foreach (var setup in setups)
                setup.CleanUp(ref failures);
        }
    }

    /// <summary>Throws what cleanup threw, if anything.</summary>
    /// <param name="failures">The exceptions, or <see langword="null"/> when there were none.</param>
    private static void Rethrow(List<Exception>? failures)
    {
        if (failures is null)
            return;

        if (failures.Count == 1)
            ExceptionDispatchInfo.Throw(failures[0]);

        throw new AggregateException("More than one cleanup failed.", failures);
    }

    /// <summary>Changes one value of an Element, and presents a frame if the value is new.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="id">The Element.</param>
    /// <param name="slot">The value in the Element store.</param>
    /// <param name="value">The new value.</param>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void SetElement<T>(ElementId id, ref T slot, T value)
        where T : IEquatable<T>
    {
        VerifyUiThread();

        if (slot.Equals(value))
            return;

        slot = value;
        Elements.MarkDamaged(id);
        Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Changes the text of a Text, and presents a frame if the text is new.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="content">The new text.</param>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void SetTextContent(ElementId id, string content)
    {
        ArgumentNullException.ThrowIfNull(content);

        VerifyUiThread();
        if (content == Elements.Content(id))
            return;

        Elements.SetContent(id, content);
        Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Changes whether a Text wraps, and presents a frame if that is new.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="wrapping">The wrapping.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="wrapping"/> is no value of <see cref="TextWrapping"/>.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void SetTextWrapping(ElementId id, TextWrapping wrapping)
    {
        if (wrapping is not (TextWrapping.Wrap or TextWrapping.SingleLine))
            throw new ArgumentOutOfRangeException(nameof(wrapping), wrapping, "A Text either wraps or stays on one line.");

        VerifyUiThread();
        if (wrapping == Elements.Wrapping(id))
            return;

        Elements.SetWrapping(id, wrapping);
        Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Changes the font of a Text, and presents a frame if the font is new.</summary>
    /// <param name="id">The Text.</param>
    /// <param name="font">The new font.</param>
    /// <exception cref="ArgumentException">The family of <paramref name="font"/> is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of <paramref name="font"/> is not a positive number.</exception>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    internal void SetTextFont(ElementId id, Font font)
    {
        VerifyUiThread();
        Elements.KeepFont(id);
        if (font == Elements.Font(id))
            return;

        var face = FindFace(font, nameof(font));
        Elements.SetFont(id, font, face);
        Changed(id, InvalidationReason.ElementChanged);
    }

    /// <summary>Gets the rectangle of a Text, shaping it first if its text or font changed since the last frame.</summary>
    /// <param name="id">The Text.</param>
    /// <returns>The rectangle of the Text.</returns>
    /// <exception cref="InvalidOperationException">The Text must be shaped, and the method is called from a thread other than the UI thread.</exception>
    internal Rect GetShapedBounds(ElementId id)
    {
        Elements.VerifyAlive(id);
        UpdateLayout();
        if (Elements.NeedsShaping(id))
        {
            VerifyUiThread();
            Elements.Shape(id, _shaper);
        }

        return Elements.Bounds(id);
    }

    /// <summary>Finds the font face of a font through the platform.</summary>
    /// <param name="font">The font.</param>
    /// <param name="name">The name of the argument that holds it.</param>
    /// <returns>The font face.</returns>
    /// <exception cref="ArgumentException">The family of <paramref name="font"/> is empty or not installed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The size of <paramref name="font"/> is not a positive number.</exception>
    private FontFace FindFace(Font font, string name)
    {
        if (string.IsNullOrEmpty(font.Family))
            throw new ArgumentException("The font family must not be empty.", name);

        if (!(font.Size > 0f) || float.IsPositiveInfinity(font.Size))
            throw new ArgumentOutOfRangeException(name, font.Size, "The font size must be a positive number of pixels.");

        if (!_fonts.TryFindFace(font.Family, out var face))
            throw new ArgumentException($"No font family named '{font.Family}' is installed.", name);

        return face;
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

    /// <summary>Grows every draw list buffer to hold the draw list of every Element, so frames allocate nothing once the Elements exist and are shaped.</summary>
    private void ReserveDrawLists()
    {
        foreach (var drawList in _drawLists)
        {
            drawList.Reserve(Elements.BoxCount, Elements.GlyphRunCount, Elements.GlyphCount);
            drawList.ReserveImages(Elements.ImageCount);
            drawList.ReserveClips(Elements.OverflowCount);
        }
    }

    /// <summary>Makes room in every draw list buffer for the most regions the <see cref="DamageStrategy"/> keeps.</summary>
    private void ReserveDamage()
    {
        // A buffer the render thread still reads gets a new array rather than a longer one, so its packet stays unchanged.
        foreach (var drawList in _drawLists)
            drawList.ReserveDamage(DamageStrategy.MaxRegions);
    }

    /// <summary>Marks the whole window as changed, so it presents one frame soon that redraws everything.</summary>
    /// <remarks>Changes made through the window and its Elements are tracked by themselves and redraw only what they changed, so they need no call to this.</remarks>
    /// <exception cref="InvalidOperationException">The method is called from a thread other than the UI thread.</exception>
    public void Invalidate()
    {
        VerifyUiThread();

        RedrawEverything(InvalidationReason.Requested);
    }

    /// <summary>Damages the whole window, records why, and asks for a frame.</summary>
    /// <param name="reason">What happened.</param>
    private void RedrawEverything(InvalidationReason reason)
    {
        Elements.Damage.AddEverything();
        Changed(ElementId.Root, reason);
    }

    /// <summary>Records an Invalidation Cause, and asks for a frame.</summary>
    /// <param name="id">The Element the cause concerns, or <see cref="ElementId.Root"/> for the window.</param>
    /// <param name="reason">What happened.</param>
    private void Changed(ElementId id, InvalidationReason reason)
    {
        InvalidationCauseLog.RecordElement(Id, id, reason);
        RequestFrame();
    }

    /// <summary>Asks the platform for a frame, unless one is already asked for.</summary>
    private void RequestFrame()
    {
        if (_invalid || IsClosed)
            return;

        _invalid = true;
        if (!_isWaking)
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
        FlightRecorder?.Dispose();

        if (_ownsFrameQueue)
            FrameQueue.Dispose();
    }

    /// <summary>Applies the queued Signal writes and runs the due Wake-ups, then presents a frame if something changed, even when one of them threw.</summary>
    /// <exception cref="Exception">A queued write or a Wake-up threw. The changes that were made are still presented.</exception>
    private void RunFrame()
    {
        if (IsClosed)
            return;

        SyncFocus();

        // The platform has already cleared its frame request, and Invalidate makes no other while the window is invalid, so this frame must be built now.
        try
        {
            Update();
        }
        finally
        {
            TakePictureChanges();
            if (_invalid && !IsClosed)
                BuildFrame();
        }
    }

    /// <summary>Notes when an Input Event reached the window, so the frame it leads to can report its latency, then handles the event.</summary>
    /// <param name="input">The Input Event.</param>
    private void ReceiveInput(in InputEvent input)
    {
        var timestamp = input.Timestamp;
        if (timestamp != 0 && _oldestInput == 0)
            _oldestInput = timestamp;

        OnInput(input);

        // An event that asked for no frame leads to none, and must not make a later frame look late.
        if (!_invalid && !FrameQueue.HasQueuedWrites)
            _oldestInput = 0;
    }

    /// <summary>Builds the frame packet on the UI thread and hands it to the render thread.</summary>
    private void BuildFrame()
    {
        var startTime = Stopwatch.GetTimestamp();
        var startBytes = GC.GetAllocatedBytesForCurrentThread();

        _invalid = false;
        var shaped = Elements.ShapeChangedTexts(_shaper);
        var layoutFailure = TryLayOut();
        Elements.WrapTexts(_shaper);
        ReserveDrawLists();

        int buffer;
        lock (_gate)
            buffer = FreeDrawListBuffer();

        var packet = BuildPacket(++_frameNumber, _drawLists[buffer]);

        lock (_gate)
        {
            // A packet the render thread has not taken is replaced, so this one redraws what that one would have.
            var damage = Elements.Damage;
            if (_hasPendingPacket)
                damage.Add(_pendingPacket.Damage.Span);

            packet = packet with { Damage = _drawLists[buffer].CopyDamage(damage.Regions) };
            damage.Clear();

            // A packet that is replaced carries its Input Events into the one that redraws it, so latency counts from the oldest.
            var oldestInput = _hasPendingPacket && _pendingCost.OldestInput != 0 ? _pendingCost.OldestInput : _oldestInput;
            _oldestInput = 0;

            var cost = new UiFrameCost(Stopwatch.GetElapsedTime(startTime), GC.GetAllocatedBytesForCurrentThread() - startBytes, shaped, oldestInput);
            _pendingPacket = packet;
            _pendingCost = cost;
            _pendingBuffer = buffer;
            _hasPendingPacket = true;
            _lastHandedOver = packet.FrameNumber;
            Monitor.PulseAll(_gate);
        }

        layoutFailure?.Throw();
    }

    /// <summary>Picks the draw list buffer that neither the render thread nor the waiting packet uses.</summary>
    /// <returns>The index of a buffer in <see cref="_drawLists"/> that the UI thread may overwrite.</returns>
    /// <remarks>Call it while holding <see cref="_gate"/>.</remarks>
    private int FreeDrawListBuffer()
    {
        for (var i = 0; i < _drawLists.Length; i++)
        {
            if (i != _renderingBuffer && i != _pendingBuffer)
                return i;
        }

        throw new InvalidOperationException("Every draw list buffer is in use, which three buffers rule out.");
    }

    /// <summary>Writes the draw list of every Element into a buffer that <see cref="ReserveDrawLists"/> has sized, gathers the Damage of changed Elements, and wraps the draw list in a frame packet.</summary>
    /// <param name="frameNumber">The number of the frame.</param>
    /// <param name="drawList">The buffer.</param>
    /// <returns>The frame packet, which gets its Damage when it is handed over.</returns>
    private FramePacket BuildPacket(long frameNumber, DrawListBuffer drawList)
    {
        if (Elements.Damage.Size != _size)
            Elements.Damage.Resize(_size);

        drawList.ReleasePictures();
        Elements.WriteDrawList(drawList.Quads, drawList.GlyphRuns, drawList.Glyphs, drawList);

        return new FramePacket(
            frameNumber,
            _size,
            Background,
            new ReadOnlyMemory<Quad>(drawList.Quads, 0, Elements.DrawnBoxCount),
            new ReadOnlyMemory<GlyphRun>(drawList.GlyphRuns, 0, Elements.DrawnGlyphRunCount),
            new ReadOnlyMemory<Glyph>(drawList.Glyphs, 0, Elements.DrawnGlyphCount),
            Images: new ReadOnlyMemory<ImageQuad>(drawList.Images, 0, drawList.ImageCount),
            Clips: new ReadOnlyMemory<ClipRegion>(drawList.Clips, 0, Elements.ClipCount));
    }

    /// <summary>Applies a new client size on the UI thread.</summary>
    /// <param name="size">The new client size.</param>
    private void OnResized(PixelSize size)
    {
        // A minimized window has no area, and a swap chain cannot have none, so the last frame stays until it is restored.
        if (size.IsEmpty || size == _size)
            return;

        _size = size;
        Elements.ResizeRoot(size);
        RedrawEverything(InvalidationReason.WindowResized);
    }

    /// <summary>Stops the render thread once the operating system window has closed.</summary>
    private void OnClosed()
    {
        if (IsClosed)
            return;

        IsClosed = true;
        StopHotReload();
        FrameQueue.WriteWaiting -= _platformWindow.RequestFrame;

        lock (_gate)
        {
            _stopping = true;
            Monitor.PulseAll(_gate);
        }

        // Releasing a swap chain can send messages to this thread, so a plain Join could deadlock until the surface is gone.
        while (!HasRenderThreadEnded())
            _platform.Wait(_frameDone);

        _renderThread.Join();

        List<Exception>? failures = null;
        Unmount(ElementId.Root, ref failures);
        ReleasePictures();
        Rethrow(failures);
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
                var inputLatency = uiCost.OldestInput == 0 ? TimeSpan.Zero : Stopwatch.GetElapsedTime(uiCost.OldestInput, presentedTimestamp);
                Timeline.Add(new FrameRecord(packet.FrameNumber, uiCost.Time, uiCost.AllocatedBytes, renderTime, renderBytes, presentedTimestamp, uiCost.ShapedTextElements, surface.Pictures, surface.Glyphs, inputLatency));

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

    /// <summary>Throws unless the caller may change the window: it is on the UI thread, and no layout is running.</summary>
    /// <exception cref="InvalidOperationException">The caller is on another thread, or a layout is running.</exception>
    internal void VerifyUiThread()
    {
        if (System.Environment.CurrentManagedThreadId != _uiThreadId)
            throw new InvalidOperationException("A window may only be changed on the thread that created it.");

        if (_isLayingOut && !_isRealizing)
            throw new InvalidOperationException("A window may not be changed while a layout runs; a layout only measures and arranges its children.");
    }

    /// <summary>What the UI thread spent building one frame packet.</summary>
    /// <param name="Time">The time spent.</param>
    /// <param name="AllocatedBytes">The bytes allocated.</param>
    /// <param name="ShapedTextElements">The number of Text Elements shaped.</param>
    /// <param name="OldestInput">The <see cref="Stopwatch"/> timestamp of the oldest Input Event the frame contains, or <c>0</c> when it contains none.</param>
    private readonly record struct UiFrameCost(TimeSpan Time, long AllocatedBytes, int ShapedTextElements, long OldestInput = 0);

    /// <summary>Forwards the events of the operating system window to the window on the UI thread.</summary>
    /// <param name="owner">The window that receives the events.</param>
    private sealed class Events(Window owner) : IPlatformWindowEvents
    {
        /// <inheritdoc/>
        public void OnResized(PixelSize size) => owner.OnResized(size);

        /// <inheritdoc/>
        public void OnFrameRequested() => owner.RunFrame();

        /// <inheritdoc/>
        public void OnInput(in InputEvent input) => owner.ReceiveInput(input);

        /// <inheritdoc/>
        public void OnActivationChanged(bool isActive) => owner.OnActivationChanged(isActive);

        /// <inheritdoc/>
        public void OnClosed() => owner.OnClosed();
    }
}
