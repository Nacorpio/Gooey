using System.Diagnostics;
using Gooey.Input;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Scrolls a virtualized Chat List of 100,000 messages by wheel and by pointer movement, in a window that shows about twenty of them at a time.</summary>
/// <remarks>
/// <para>
/// A step gives the window one input, runs the frame the input requested, and reports whether a frame was presented and
/// the bytes the UI thread allocated for it and the render thread allocated while it presented it. The Scenario reaches the window through delegates, so it
/// runs against Direct3D 12 in CI and against a recording backend in tests.
/// </para>
/// <para>
/// A message is a row of an avatar, a bubble, an author and a body, so a row holds five Elements. The bubble follows the
/// pointer: it takes a lighter fill while the pointer is over it. Rows differ in height, so the list measures them as they
/// come into view, and the bodies repeat after 64 messages, so the Scenario builds no string while it runs.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(ChatListScrollScenario.WindowSize);
/// var scenario = ChatListScrollScenario.For(headless, new Font("Segoe UI", 12f));
/// var frame = scenario.Wheel(96f);
/// </code>
/// </example>
public sealed class ChatListScrollScenario
{
    /// <summary>The number of messages in the list.</summary>
    public const int MessageCount = 100_000;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The fill of a bubble the pointer is not over.</summary>
    private static readonly Color _bubble = new(0.92f, 0.94f, 0.98f);

    /// <summary>The fill of a bubble the pointer is over.</summary>
    private static readonly Color _hovered = new(0.82f, 0.88f, 0.98f);

    /// <summary>The authors of the messages, in turn.</summary>
    private static readonly string[] _authors = ["Ada", "Grace", "Linus", "Margaret", "Dennis", "Barbara", "Ken", "Frances"];

    /// <summary>The bodies of the messages, in turn: one, two and three lines.</summary>
    private static readonly string[] _bodies = BuildBodies();

    /// <summary>The window.</summary>
    private readonly Window _window;

    /// <summary>Gives the window a wheel report.</summary>
    private readonly Action<Point, float, float> _sendWheel;

    /// <summary>Gives the window a pointer move.</summary>
    private readonly Action<Point> _sendMove;

    /// <summary>Runs the frame the window requested, without waiting for it to be presented.</summary>
    private readonly Action _runPendingFrames;

    /// <summary>The font of the authors and the bodies.</summary>
    private readonly Font _font;

    /// <summary>The scrolling Box.</summary>
    private Box? _scroller;

    /// <summary>Creates a Scenario that has not mounted its list.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>.</param>
    /// <param name="sendWheel">Gives the window a wheel report at a position, with a distance along and a distance down.</param>
    /// <param name="sendMove">Gives the window a pointer move to a position.</param>
    /// <param name="runPendingFrames">Runs the frame the window requested, if any, on the UI thread, and does not wait for it to be presented.</param>
    /// <param name="font">The font of the authors and the bodies.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public ChatListScrollScenario(Window window, Action<Point, float, float> sendWheel, Action<Point> sendMove, Action runPendingFrames, Font font)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(sendWheel);
        ArgumentNullException.ThrowIfNull(sendMove);
        ArgumentNullException.ThrowIfNull(runPendingFrames);

        _window = window;
        _sendWheel = sendWheel;
        _sendMove = sendMove;
        _runPendingFrames = runPendingFrames;
        _font = font;
    }

    /// <summary>Gets the window.</summary>
    public Window Window => _window;

    /// <summary>Gets the point over the list where the Scenario wheels.</summary>
    public static Point WheelPoint => new(600f, 540f);

    /// <summary>Gets the scrolling Box of the list, which exists once <see cref="Mount"/> has run.</summary>
    public Box Scroller => _scroller ?? throw new InvalidOperationException("The list was not mounted.");

    /// <summary>Creates a Scenario over a headless window.</summary>
    /// <param name="headless">The window, of <see cref="WindowSize"/>, which the caller keeps open.</param>
    /// <param name="font">The font of the authors and the bodies.</param>
    /// <returns>The Scenario, which has mounted its list and presented the first frame.</returns>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static ChatListScrollScenario For(HeadlessWindow headless, Font font)
    {
        ArgumentNullException.ThrowIfNull(headless);

        var platform = headless.Platform;
        var scenario = new ChatListScrollScenario(
            headless.Window,
            (position, deltaX, deltaY) => platform.SendWheel(position, deltaX, deltaY),
            position => platform.SendPointer(PointerEventKind.Move, position),
            platform.RunPendingFrames,
            font);
        scenario.Mount();
        headless.RenderFrames();

        return scenario;
    }

    /// <summary>Adds the list to the window.</summary>
    public void Mount()
    {
        var messages = new SignalCollection<Message>(Enumerable.Range(0, MessageCount).Select(static index => new Message(_authors[index % _authors.Length], _bodies[index % _bodies.Length])));
        var scroller = _window.AddBox(new Rect(0f, 0f, WindowSize.Width, WindowSize.Height), Color.White);
        scroller.Overflow = Overflow.Scroll;
        scroller.MountVirtual(messages, (setup, item) => Row(setup, item, _font), new VirtualListLayout { EstimatedItemHeight = 52f });
        _scroller = scroller;
    }

    /// <summary>Wheels the list and runs the frame.</summary>
    /// <param name="deltaY">The distance down, in physical pixels. A negative distance scrolls up.</param>
    /// <returns>What the step did.</returns>
    public ChatListScrollFrame Wheel(float deltaY) => Step(this, deltaY, default, static (scenario, delta, _) => scenario._sendWheel(WheelPoint, 0f, delta));

    /// <summary>Moves the pointer and runs the frame.</summary>
    /// <param name="position">Where the pointer moves to.</param>
    /// <returns>What the step did.</returns>
    public ChatListScrollFrame Move(Point position) => Step(this, 0f, position, static (scenario, _, position) => scenario._sendMove(position));

    /// <summary>Runs a frame although no input arrived.</summary>
    /// <returns>What the step did: no frame is presented, and nothing is allocated.</returns>
    public ChatListScrollFrame Idle() => Step(this, 0f, default, static (_, _, _) => { });

    /// <summary>Makes an input and runs the frame it requested.</summary>
    /// <param name="scenario">The Scenario.</param>
    /// <param name="delta">The distance of a wheel report.</param>
    /// <param name="position">The position of a pointer move.</param>
    /// <param name="input">Gives the window the input.</param>
    /// <returns>What the step did.</returns>
    private static ChatListScrollFrame Step(ChatListScrollScenario scenario, float delta, Point position, Action<ChatListScrollScenario, float, Point> input)
    {
        var timeline = scenario._window.Timeline;
        var presented = timeline.FramesPresented;
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();

        input(scenario, delta, position);
        scenario._runPendingFrames();

        // Only the Scenario waits for each frame to be presented, so the bytes that wait may allocate are not counted.
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        var time = Stopwatch.GetElapsedTime(started);
        scenario._window.Flush();
        if (timeline.FramesPresented == presented || !timeline.TryGetLatest(out var frame))
            return new(false, time, bytes, 0);

        return new(true, time, bytes, frame.RenderAllocatedBytes);
    }

    /// <summary>Builds the bodies of the messages.</summary>
    /// <returns>64 bodies of one, two and three lines.</returns>
    private static string[] BuildBodies()
    {
        var bodies = new string[64];
        for (var i = 0; i < bodies.Length; i++)
        {
            var lines = (i % 3) + 1;
            bodies[i] = string.Join('\n', Enumerable.Range(0, lines).Select(line => $"Message {i}, line {line + 1}: the list builds only the rows in view."));
        }

        return bodies;
    }

    /// <summary>The Component of one row: an avatar, a bubble, an author and a body.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="item">The message.</param>
    /// <param name="font">The font of the Texts.</param>
    /// <returns>The row.</returns>
    private static Element Row(ComponentSetup setup, VirtualItem<Message> item, Font font)
    {
        var row = setup.AddBox(new Rect(0f, 0f, 0f, 52f), Color.White);
        _ = row.AddBox(new Rect(12f, 8f, 32f, 32f), new Color(0.35f, 0.5f, 0.85f), 16f);
        var bubble = row.AddBox(new Rect(56f, 4f, 560f, 44f), _bubble, 10f);
        var author = bubble.AddText(new Point(12f, 4f), "", font, new Color(0.2f, 0.3f, 0.6f));
        var body = bubble.AddText(new Point(12f, 22f), "", font, Color.Black);
        bubble.AddBehavior(new HoverFill(bubble));
        ((Element)row).Bind(item.Item, (row, bubble, author, body), static (parts, message) =>
        {
            var height = message.Height;
            parts.row.Bounds = new Rect(0f, 0f, 0f, height + 8f);
            parts.bubble.Bounds = new Rect(56f, 4f, 560f, height);
            parts.author.Content = message.Author;
            parts.body.Content = message.Body;
        });

        return row;
    }

    /// <summary>A message of the list.</summary>
    /// <param name="Author">The author.</param>
    /// <param name="Body">The body, of one to three lines.</param>
    private sealed record Message(string Author, string Body)
    {
        /// <summary>Gets the height of the bubble of the message, in physical pixels.</summary>
        public float Height { get; } = 28f + (16f * (Body.Count(static character => character == '\n') + 1));
    }

    /// <summary>A Behavior that fills a bubble while the pointer is over it.</summary>
    /// <param name="bubble">The bubble.</param>
    private sealed class HoverFill(Box bubble) : Behavior
    {
        /// <inheritdoc/>
        public override void Handle(in InputEvent input, ref InputContext context)
        {
        }

        /// <inheritdoc/>
        public override void OnPointerEnter(in PointerInput pointer) => bubble.Fill = _hovered;

        /// <inheritdoc/>
        public override void OnPointerExit(in PointerInput pointer) => bubble.Fill = _bubble;
    }
}
