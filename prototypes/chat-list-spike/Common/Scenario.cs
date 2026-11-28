using System.Diagnostics;

namespace ChatListSpike;

/// <summary>PROTOTYPE. The Chat List Scenario and its measurement loop, identical for both variants.</summary>
public static class Scenario
{
    public const int MessageCount = 100_000;
    public const int ViewportWidth = 900;
    public const int ViewportHeight = 1000;
    public const float FontSize = 15f;
    public const int LineHeight = 20;
    public const int Baseline = 15;
    public const int BubblePaddingX = 12;
    public const int BubblePaddingY = 8;
    public const int BubbleMargin = 16;
    public const int Gap = 8;
    public const float BubbleRadius = 10f;
    public const uint BackgroundColor = 0xFFFFFFFF;
    public const uint TextColor = 0xFF1A1A1A;
    public const uint IncomingColor = 0xFFE9ECEF;
    public const uint OutgoingColor = 0xFFCFE4FF;

    /// <summary>Gets the height of a message bubble with the given number of lines, in pixels.</summary>
    public static int MessageHeight(int lineCount) => lineCount * LineHeight + 2 * BubblePaddingY;

    /// <summary>Gets the left edge of a message bubble, in pixels.</summary>
    public static float BubbleX(int id, float textWidth) =>
        (id & 1) == 0 ? BubbleMargin : ViewportWidth - BubbleMargin - textWidth - 2 * BubblePaddingX;

    /// <summary>Gets the bubble color of a message, as 0xAARRGGBB.</summary>
    public static uint BubbleColor(int id) => (id & 1) == 0 ? IncomingColor : OutgoingColor;

    /// <summary>Runs the Scenario: opens the window, builds the variant, scrolls and measures, then writes the report.</summary>
    public static int Run(string variant, string[] args, Func<GpuWindow, IChatListRenderer> create)
    {
        var processStart = Process.GetCurrentProcess().StartTime.ToUniversalTime();
        var seconds = ReadArg(args, "--seconds", 30.0);
        var warmup = ReadArg(args, "--warmup", 2.0);
        var speed = ReadArg(args, "--speed", 3000.0);

        HarfBuzzLoader.Load();
        using var window = new GpuWindow($"Chat List spike: {variant}", ViewportWidth, ViewportHeight);
        var renderer = create(window);
        var maxOffset = renderer.ContentHeight - ViewportHeight;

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

            var offset = Math.Min(maxOffset, speed * (now - scrollStart) / frequency);
            window.BeginFrame();
            renderer.Render(window, offset);
            window.Present();
        }

        window.WaitIdle();
        var report = recorder.Report(variant, startupMs, speed, warmup, renderer.Describe());
        Console.WriteLine(report);
        var directory = Path.Combine(AppContext.BaseDirectory, "results");
        Directory.CreateDirectory(directory);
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
    int ContentHeight { get; }

    /// <summary>Records and submits one frame into the current back buffer at the given scroll offset, in pixels.</summary>
    void Render(GpuWindow window, double scrollOffset);

    /// <summary>Gets a short description of the variant's state for the report.</summary>
    string Describe();
}
