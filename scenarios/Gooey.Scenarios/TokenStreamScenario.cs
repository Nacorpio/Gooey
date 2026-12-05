using System.Diagnostics;
using System.Text;
using Gooey.Rendering;
using Gooey.Testing;

namespace Gooey.Scenarios;

/// <summary>Streams a reply into one wrapped Text of a dense window at 100 tokens per second, while a background thread writes it.</summary>
/// <remarks>
/// <para>
/// Time comes from the paused Animation Clock of the window, which each <see cref="Tick"/> steps by one refresh of a
/// 120 Hz display. The tokens that are due by then are written to a Signal by another thread, and the tick waits for
/// them before it runs the frame, so every run writes the same tokens and presents the same frames.
/// </para>
/// <para>
/// The reply stands in a column at the left of the window. It wraps at the width of the column, starts a new paragraph
/// now and then, and so grows downward and pushes the bar that follows it. Beside the column the window holds a grid of
/// cards, and above them a caret that blinks on a Wake-up, so some frames present without a new token.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(TokenStreamScenario.WindowSize);
/// using var scenario = new TokenStreamScenario(headless, tokenCapacity: 1000);
/// var tick = scenario.Tick();
/// </code>
/// </example>
public sealed class TokenStreamScenario : IDisposable
{
    /// <summary>The number of tokens written in each second of the clock.</summary>
    public const int TokensPerSecond = 100;

    /// <summary>The number of ticks in each second of the clock.</summary>
    public const int TicksPerSecond = 120;

    /// <summary>The width in pixels of the area at the left of the window that holds the column of the reply.</summary>
    public const int ReplyAreaWidth = 704;

    /// <summary>The height in pixels of the band above the cards that holds the caret.</summary>
    public const int CaretBandHeight = 32;

    /// <summary>The number of tokens in each paragraph of the reply.</summary>
    private const int TokensPerParagraph = 60;

    /// <summary>The number of columns of cards.</summary>
    private const int Columns = 6;

    /// <summary>The number of rows of cards.</summary>
    private const int Rows = 60;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The color of the bar that follows the reply.</summary>
    public static readonly Color FollowerColor = new(0.25f, 0.45f, 0.85f);

    /// <summary>The tokens the reply is made of, in turn.</summary>
    private static readonly string[] _vocabulary = [" The", " window", " streams", " a", " reply", ",", " one", " token", " at", " a", " time", "."];

    /// <summary>The time before the first blink of the caret, which falls on a tick without a new token.</summary>
    private static readonly TimeSpan _firstBlink = TimeSpan.FromMilliseconds(555);

    /// <summary>The time between two blinks of the caret: 66 ticks, so every blink falls on a tick without a new token.</summary>
    private static readonly TimeSpan _blink = TimeSpan.FromMilliseconds(550);

    /// <summary>The window.</summary>
    private readonly HeadlessWindow _headless;

    /// <summary>The reply as it reads after each token, built up front so that writing a token allocates nothing.</summary>
    private readonly string[] _replies;

    /// <summary>The reply, which the producer writes.</summary>
    private readonly Signal<string> _reply;

    /// <summary>The time of the clock when the stream began.</summary>
    private readonly TimeSpan _start;

    /// <summary>Set when the producer is to write the next token, or to end.</summary>
    private readonly AutoResetEvent _due = new(false);

    /// <summary>Set when the producer has written a token.</summary>
    private readonly AutoResetEvent _written = new(false);

    /// <summary>The background thread that writes the tokens.</summary>
    private readonly Thread _producer;

    /// <summary>The number of ticks so far.</summary>
    private long _ticks;

    /// <summary>Whether the producer is to end.</summary>
    private volatile bool _isStopping;

    /// <summary>Creates a Scenario that has mounted its Components in a window and written no token.</summary>
    /// <param name="headless">The window, of <see cref="WindowSize"/>, which the caller keeps open until the Scenario is disposed.</param>
    /// <param name="tokenCapacity">The number of tokens after which the stream ends.</param>
    public TokenStreamScenario(HeadlessWindow headless, int tokenCapacity)
    {
        ArgumentNullException.ThrowIfNull(headless);
        ArgumentOutOfRangeException.ThrowIfLessThan(tokenCapacity, 1);

        _headless = headless;
        _replies = BuildReplies(tokenCapacity);

        var window = headless.Window;
        var clock = window.AnimationClock;
        clock.Pause();
        _start = clock.Now;

        _reply = new Signal<string>("");
        window.Mount(Reply, _reply);
        window.Mount(Caret, new Rect(WindowSize.Width - 16f, 8f, 2f, 16f));
        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
                window.Mount(Card, (new Rect(ReplyAreaWidth + (column * 202f), CaretBandHeight + 4f + (row * 17f), 198f, 15f), (row * Columns) + column));
        }

        _producer = new Thread(Produce) { IsBackground = true, Name = "Token producer" };
        _producer.Start();
    }

    /// <summary>Gets the number of tokens written so far. The default is <c>0</c>.</summary>
    public int TokensWritten { get; private set; }

    /// <summary>Steps the clock by one refresh of the display, has the tokens that are due written, and runs the frame.</summary>
    /// <returns>What the tick did.</returns>
    public TokenStreamTick Tick()
    {
        var clock = _headless.Window.AnimationClock;
        var elapsed = TimeSpan.FromTicks(++_ticks * TimeSpan.TicksPerSecond / TicksPerSecond);
        clock.Step(_start + elapsed - clock.Now);

        var due = (int)Math.Min(elapsed.Ticks * TokensPerSecond / TimeSpan.TicksPerSecond, _replies.Length);
        var newTokens = due - TokensWritten;
        for (; TokensWritten < due; TokensWritten++)
        {
            _due.Set();
            _written.WaitOne();
        }

        var timeline = _headless.Timeline;
        var presented = timeline.FramesPresented;
        var bytes = GC.GetAllocatedBytesForCurrentThread();
        var started = Stopwatch.GetTimestamp();

        _headless.Platform.RunPendingFrames();

        // Only the Scenario waits for each frame to be presented, so the bytes that wait may allocate are not counted.
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        _headless.Window.Flush();
        var time = Stopwatch.GetElapsedTime(started);
        if (timeline.FramesPresented == presented || !timeline.TryGetLatest(out var frame))
            return new(newTokens, false, time, bytes, 0);

        return new(newTokens, true, time, bytes + frame.RenderAllocatedBytes, frame.ShapedTextElements);
    }

    /// <summary>Ends the producer thread.</summary>
    public void Dispose()
    {
        if (_isStopping)
            return;

        _isStopping = true;
        _due.Set();
        _producer.Join();
        _due.Dispose();
        _written.Dispose();
    }

    /// <summary>Builds the reply as it reads after each token.</summary>
    /// <param name="count">The number of tokens.</param>
    /// <returns>The replies, the first of one token.</returns>
    private static string[] BuildReplies(int count)
    {
        var replies = new string[count];
        var reply = new StringBuilder();
        for (var i = 0; i < count; i++)
        {
            var token = i % TokensPerParagraph == TokensPerParagraph - 1 ? ".\n" : _vocabulary[i % _vocabulary.Length];
            replies[i] = reply.Append(token).ToString();
        }

        return replies;
    }

    /// <summary>The Component of the streaming reply: a column that stacks one Text bound to the Signal and the bar that follows it.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="reply">The Signal.</param>
    /// <returns>The column.</returns>
    private static Element Reply(ComponentSetup setup, Signal<string> reply)
    {
        var column = setup.AddBox(new Rect(8f, 8f, ReplyAreaWidth - 16f, WindowSize.Height - 16f), Color.White);
        column.Layout = new StackLayout { Gap = 4f };
        var text = column.AddText(default, "", new Font("Segoe UI", 12f), Color.Black);
        text.BindContent(reply);
        column.AddBox(new Rect(0f, 0f, 0f, 3f), FollowerColor);

        return column;
    }

    /// <summary>The Component of a blinking caret.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="bounds">Where the caret is.</param>
    /// <returns>The Box of the caret.</returns>
    private static Element Caret(ComponentSetup setup, Rect bounds)
    {
        var caret = setup.AddBox(bounds, Color.Black);
        setup.Environment.Get<AnimationClock>().Schedule(_firstBlink, caret, static (caret, wakeUp) =>
        {
            caret.Fill = caret.Fill == Color.Black ? Color.White : Color.Black;
            wakeUp.ScheduleAt(wakeUp.Due + _blink);
        });

        return caret;
    }

    /// <summary>The Component of one card of the grid: a background, a status dot, a name and a value.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="card">Where the card is, and its number.</param>
    /// <returns>The background of the card.</returns>
    private static Element Card(ComponentSetup setup, (Rect Bounds, int Number) card)
    {
        var (bounds, number) = card;
        var font = new Font("Segoe UI", 11f);
        var background = setup.AddBox(bounds, new Color(0.94f, 0.95f, 0.97f), cornerRadius: 3f);
        background.AddBox(new Rect(4f, 4f, 7f, 7f), new Color(0.2f, 0.65f, 0.35f), cornerRadius: 3.5f);
        background.AddText(new Point(16f, 1f), $"Agent run {number:D3}", font, Color.Black);
        background.AddText(new Point(124f, 1f), $"{number * 37 % 1000} tokens", font, Color.Black);

        return background;
    }

    /// <summary>Writes one token each time one is due, until the Scenario is disposed.</summary>
    private void Produce()
    {
        var next = 0;
        while (true)
        {
            _due.WaitOne();
            if (_isStopping)
                return;

            _reply.Value = _replies[next++];
            _written.Set();
        }
    }
}
