using System.Diagnostics;

namespace ChatListSpike;

/// <summary>PROTOTYPE. The Chat List Scenario and its measurement loop, identical for both variants.</summary>
public static class Scenario
{
    public const int MessageCount = 100_000;
    public const uint BackgroundColor = 0xFFFFFFFF;
    public const uint TextColor = 0xFF1A1A1A;
    public const uint IncomingColor = 0xFFE9ECEF;
    public const uint OutgoingColor = 0xFFCFE4FF;

    /// <summary>Gets whether this run is the dense Scenario: a full-screen window with several columns of small text.</summary>
    public static bool Dense { get; private set; }

    /// <summary>Gets the number of list columns side by side. Each column shows a different part of the same list.</summary>
    public static int Columns { get; private set; } = 1;

    /// <summary>Gets the client width of the window, in pixels.</summary>
    public static int ViewportWidth { get; private set; } = 900;

    /// <summary>Gets the client height of the window, in pixels.</summary>
    public static int ViewportHeight { get; private set; } = 1000;

    /// <summary>Gets the font size, in pixels.</summary>
    public static float FontSize { get; private set; } = 15f;

    /// <summary>Gets the line height, in pixels.</summary>
    public static int LineHeight { get; private set; } = 20;

    /// <summary>Gets the distance from the top of a line to its baseline, in pixels.</summary>
    public static int Baseline { get; private set; } = 15;

    /// <summary>Gets the horizontal padding inside a bubble, in pixels.</summary>
    public static int BubblePaddingX { get; private set; } = 12;

    /// <summary>Gets the vertical padding inside a bubble, in pixels.</summary>
    public static int BubblePaddingY { get; private set; } = 8;

    /// <summary>Gets the space between a bubble and its column edge, in pixels.</summary>
    public static int BubbleMargin { get; private set; } = 16;

    /// <summary>Gets the space between two bubbles, in pixels.</summary>
    public static int Gap { get; private set; } = 8;

    /// <summary>Gets the bubble corner radius, in pixels.</summary>
    public static float BubbleRadius { get; private set; } = 10f;

    /// <summary>Gets the width of one column, in pixels.</summary>
    public static int ColumnWidth => ViewportWidth / Columns;

    /// <summary>Gets the height of a message bubble with the given number of lines, in pixels.</summary>
    public static int MessageHeight(int lineCount) => lineCount * LineHeight + 2 * BubblePaddingY;

    /// <summary>Gets the left edge of a message bubble inside its column, in pixels.</summary>
    public static float BubbleX(int id, float textWidth) =>
        (id & 1) == 0 ? BubbleMargin : ColumnWidth - BubbleMargin - textWidth - 2 * BubblePaddingX;

    /// <summary>Gets how far apart the columns start in the list, in pixels; also the largest scroll offset.</summary>
    public static int ColumnSpan(int contentHeight) => (contentHeight - ViewportHeight) / Columns;

    /// <summary>Switches to the dense Scenario when <c>--dense</c> is given. Call before anything else.</summary>
    public static void Configure(string[] args)
    {
        if (Array.IndexOf(args, "--dense") < 0)
            return;

        Dense = true;
        Columns = 4;
        ViewportWidth = 1880;
        ViewportHeight = 1000;
        FontSize = 11f;
        LineHeight = 14;
        Baseline = 11;
        BubblePaddingX = 8;
        BubblePaddingY = 4;
        BubbleMargin = 8;
        Gap = 4;
        BubbleRadius = 6f;
    }

    /// <summary>Gets the bubble color of a message, as 0xAARRGGBB.</summary>
    public static uint BubbleColor(int id) => (id & 1) == 0 ? IncomingColor : OutgoingColor;

    /// <summary>Runs the Scenario: opens the window, builds the variant, scrolls and measures, then writes the report.</summary>
    public static int Run(string variant, string[] args, Func<GpuWindow, IChatListRenderer> create)
    {
        var processStart = Process.GetCurrentProcess().StartTime.ToUniversalTime();
        var seconds = ReadArg(args, "--seconds", 30.0);
        var warmup = ReadArg(args, "--warmup", 2.0);
        var speed = ReadArg(args, "--speed", 3000.0);
        Configure(args);
        if (Dense)
            variant += "-dense";

        HarfBuzzLoader.Load();
        var paced = Array.IndexOf(args, "--paced") >= 0;
        if (paced)
            variant += "-paced";
        var x = (int)ReadArg(args, "--x", 40);
        var y = (int)ReadArg(args, "--y", 20);
        using var window = new GpuWindow($"Chat List spike: {variant}", ViewportWidth, ViewportHeight, x, y, paced);
        var renderer = create(window);
        var maxOffset = ColumnSpan(renderer.ContentHeight);

        window.BeginFrame();
        renderer.Render(window, 0);
        window.Present();
        window.WaitIdle();
        var startupMs = (DateTime.UtcNow - processStart).TotalMilliseconds;

        var recorder = new FrameRecorder(200_000);
        var frequency = (double)Stopwatch.Frequency;
        var scrollStart = Stopwatch.GetTimestamp();
        var measureFrom = scrollStart + (long)(warmup * frequency);
        var measureUntil = measureFrom + (long)(seconds * frequency);
        var measuring = false;

        while (window.PumpMessages())
        {
            var now = Stopwatch.GetTimestamp();

            if (!measuring && now >= measureFrom)
            {
                recorder.Start();
                measuring = true;
            }
            else if (measuring)
            {
                recorder.Mark();
                if (now >= measureUntil)
                    break;
            }

            window.BeginFrame();
            if (measuring)
                recorder.RecordGpu(window.LastGpuMs);
            var renderStart = Stopwatch.GetTimestamp();
            var offset = Math.Floor(Math.Min(maxOffset, speed * (renderStart - scrollStart) / frequency));
            renderer.Render(window, offset);
            recorder.RecordRender(renderStart, Stopwatch.GetTimestamp());
            window.Present();
        }

        window.WaitIdle();
        var report = recorder.Report(variant, startupMs, speed, warmup, renderer.Describe(), window.RefreshIntervalMs);
        Console.WriteLine(report);
        var directory = Path.Combine(AppContext.BaseDirectory, "results");
        Directory.CreateDirectory(directory);

        window.BeginFrame();
        renderer.Render(window, 120_000);
        window.CaptureBackBuffer(Path.Combine(directory, $"{variant}.bmp"));
        window.Present();
        File.WriteAllText(Path.Combine(directory, $"{variant}-{DateTime.Now:yyyyMMdd-HHmmss}.txt"), report);
        renderer.Dispose();
        return 0;
    }

    private static double ReadArg(string[] args, string name, double fallback)
    {
        var index = Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? double.Parse(args[index + 1]) : fallback;
    }
}

/// <summary>PROTOTYPE. One variant of the Chat List: its Element storage and its renderer.</summary>
public interface IChatListRenderer : IDisposable
{
    /// <summary>Gets the total height of all messages, in pixels.</summary>
    public int ContentHeight { get; }

    /// <summary>Records and submits one frame into the current back buffer at the given scroll offset, in pixels.</summary>
    public void Render(GpuWindow window, double scrollOffset);

    /// <summary>Gets a short description of the variant's state for the report.</summary>
    public string Describe();
}
