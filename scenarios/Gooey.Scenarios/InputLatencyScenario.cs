using System.Diagnostics;
using Gooey.Commands;
using Gooey.Input;

namespace Gooey.Scenarios;

/// <summary>Sends key and pointer input to a dense window, each Input Event followed by the frame it changes, and reports how long each took to reach the screen.</summary>
/// <remarks>
/// <para>
/// A key press changes a line of text and a pointer move changes the fill of a Box, so each Input Event requests a frame
/// of its own. Beside them the window holds a grid of cards, so the frame is a dense one. The latency of an Input Event is
/// the <see cref="Diagnostics.FrameRecord.InputLatency"/> of the frame that presents it: the time from the platform
/// receiving the event until the render thread finished presenting the frame.
/// </para>
/// <para>
/// The Scenario sends events through the delegates it is given, so it runs in a window that renders on a GPU and in one that
/// records what it would draw.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(InputLatencyScenario.WindowSize);
/// var scenario = new InputLatencyScenario(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);
/// var latency = scenario.SendKey();
/// </code>
/// </example>
public sealed class InputLatencyScenario
{
    /// <summary>The number of columns of cards.</summary>
    private const int Columns = 6;

    /// <summary>The number of rows of cards.</summary>
    private const int Rows = 60;

    /// <summary>The number of distinct lines the key presses write, which are built up front so that writing one allocates nothing.</summary>
    private const int Labels = 64;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The window.</summary>
    private readonly Window _window;

    /// <summary>Gives the window an Input Event, as the platform does.</summary>
    private readonly Action<InputEvent> _send;

    /// <summary>Runs the requested frame and waits until it is presented.</summary>
    private readonly Action _renderFrames;

    /// <summary>The first and the second place the pointer moves between.</summary>
    private readonly Point[] _places = [new(20f, 20f), new(40f, 20f)];

    /// <summary>The number of pointer moves sent.</summary>
    private int _moves;

    /// <summary>Creates a Scenario that has mounted its Elements in a window and sent no input.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>.</param>
    /// <param name="send">Gives the window an Input Event, as the platform does.</param>
    /// <param name="renderFrames">Runs the requested frame and waits until it is presented.</param>
    /// <param name="fontFamily">The family the text is set in. The default is <c>Segoe UI</c>.</param>
    public InputLatencyScenario(Window window, Action<InputEvent> send, Action renderFrames, string fontFamily = "Segoe UI")
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(send);
        ArgumentNullException.ThrowIfNull(renderFrames);
        ArgumentException.ThrowIfNullOrEmpty(fontFamily);

        _window = window;
        _send = send;
        _renderFrames = renderFrames;

        var labels = new string[Labels];
        for (var i = 0; i < labels.Length; i++)
            labels[i] = $"Typed {i:D2}";

        var line = window.AddText(new Point(8f, 40f), labels[0], new Font(fontFamily, 12f), Color.Black);
        var marker = window.AddBox(new Rect(8f, 8f, 16f, 16f), Color.Black);
        window.Root.AddBehavior(new TypeBehavior(line, labels));
        window.Root.AddBehavior(new MoveBehavior(marker));

        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                var number = (row * Columns) + column;
                var card = window.AddBox(new Rect(704f + (column * 202f), 4f + (row * 17f), 198f, 15f), new Color(0.94f, 0.95f, 0.97f), cornerRadius: 3f);
                card.AddText(new Point(16f, 1f), $"Agent run {number:D3}", new Font(fontFamily, 11f), Color.Black);
            }
        }

        _renderFrames();
    }

    /// <summary>Sends a key press and runs the frame it changes.</summary>
    /// <returns>The time from the platform receiving the press until the frame was presented.</returns>
    /// <exception cref="InvalidOperationException">The press did not present a frame that reports its latency.</exception>
    public TimeSpan SendKey() => Send(new InputEvent(new KeyInput(KeyEventKind.Down, Key.A, default, KeyModifiers.None, false, Stopwatch.GetTimestamp())));

    /// <summary>Sends a pointer move and runs the frame it changes.</summary>
    /// <returns>The time from the platform receiving the move until the frame was presented.</returns>
    /// <exception cref="InvalidOperationException">The move did not present a frame that reports its latency.</exception>
    public TimeSpan SendPointer() => Send(new InputEvent(new PointerInput(PointerEventKind.Move, _places[_moves++ & 1], PointerDevice.Mouse, 0, PointerButtons.None, PointerButtons.None, KeyModifiers.None, Stopwatch.GetTimestamp())));

    /// <summary>Gives the window an Input Event, runs the frame and reads the latency of the frame.</summary>
    /// <param name="input">The Input Event.</param>
    /// <returns>The latency of the frame.</returns>
    private TimeSpan Send(in InputEvent input)
    {
        var timeline = _window.Timeline;
        var presented = timeline.FramesPresented;

        _send(input);
        _renderFrames();

        if (timeline.FramesPresented != presented + 1 || !timeline.TryGetLatest(out var frame) || frame.InputLatency <= TimeSpan.Zero)
            throw new InvalidOperationException("An Input Event did not present a frame that reports its latency.");

        return frame.InputLatency;
    }

    /// <summary>Changes a line of text on each key press.</summary>
    /// <param name="line">The line.</param>
    /// <param name="labels">What the line reads after each press, in turn.</param>
    private sealed class TypeBehavior(Text line, string[] labels) : KeyBehavior
    {
        /// <summary>The number of presses so far.</summary>
        private int _presses;

        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context)
        {
            if (key.Kind == KeyEventKind.Down)
                line.Content = labels[++_presses % labels.Length];
        }
    }

    /// <summary>Flips the fill of a Box on each pointer move.</summary>
    /// <param name="marker">The Box.</param>
    private sealed class MoveBehavior(Box marker) : PointerBehavior
    {
        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context)
        {
            if (pointer.Kind == PointerEventKind.Move)
                marker.Fill = marker.Fill == Color.Black ? Color.White : Color.Black;
        }
    }
}
