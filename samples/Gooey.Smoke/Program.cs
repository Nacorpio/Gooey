using System.Diagnostics;
using System.Globalization;
using Gooey.Commands;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Platform.Windows;
using Gooey.Rendering.D3D12;

namespace Gooey.Smoke;

/// <summary>The NativeAOT smoke app, which CI publishes and runs to prove the packages stay trim- and AOT-clean.</summary>
/// <remarks>
/// <para>
/// The app invokes a Command by name. Then it opens a window that draws a Box and a line of text on its render thread,
/// checks that it presents its first frame, one frame for a resize, one for a write to the bound text and none while
/// idle, and closes it. With
/// <c>--interactive</c> the window stays open until the user closes it.
/// </para>
/// <para>
/// The app prints its cold start, the time from process start to its first presented frame, on a line that starts
/// with <see cref="ColdStartPrefix"/>. <c>eng/Measure-ColdStart.ps1</c> reads that line to judge the cold start
/// against its baseline (ADR-0012).
/// </para>
/// </remarks>
public static class Program
{
    /// <summary>The longest the app waits for a frame, in seconds, so a broken frame loop fails instead of hanging CI.</summary>
    private const int FrameTimeoutSeconds = 30;

    /// <summary>The start of the line that reports the cold start, followed by milliseconds with three decimals.</summary>
    private const string ColdStartPrefix = "Cold start to first frame (ms): ";

    /// <summary>Runs the smoke app.</summary>
    /// <param name="args">The command line; <c>--interactive</c> keeps the window open.</param>
    /// <returns><c>0</c> when the app ran to a clean exit, <c>1</c> when a check failed.</returns>
    public static int Main(string[] args)
    {
        if (!InvokeCommand())
            return Fail("Invoking the smoke.greet Command did not run its handler.");

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045))
            return Fail("Gooey needs Windows 10 22H2 or later.");

        var platform = new Win32Platform();
        using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Gooey smoke", new PixelSize(640, 400)))
        {
            Background = new Color(0.16f, 0.38f, 0.72f),
        };
        var message = new Signal<string>("Gooey draws text with HarfBuzz");
        window.Mount(Banner, message);

        if (args.Contains("--interactive"))
        {
            platform.Run();
            window.Flush();

            return 0;
        }

        if (!WaitForFrames(platform, window, 1))
            return Fail("The window presented no first frame.");

        var coldStart = MeasureColdStart(window.Timeline);
        Console.WriteLine(ColdStartPrefix + coldStart.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture));

        window.Resize(new PixelSize(800, 500));
        if (!WaitForFrames(platform, window, 2))
            return Fail("The window presented no frame after a resize.");

        message.Value = "Gooey binds Signals without reflection";
        if (!WaitForFrames(platform, window, 3))
            return Fail("The window presented no frame after a write to a bound Signal.");

        var idleUntil = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 4;
        while (Stopwatch.GetTimestamp() < idleUntil)
        {
            platform.DispatchPending();
            Thread.Sleep(1);
        }

        window.Flush();
        if (window.Timeline.FramesPresented != 3)
            return Fail($"The window presented {window.Timeline.FramesPresented} frames instead of 3.");

        window.Close();
        Console.WriteLine("Gooey smoke app invoked a Command, drew a Box and a line of text, bound a Signal, presented 3 frames and none while idle, and ran to a clean exit.");

        return 0;
    }

    /// <summary>A Component that shows a line of text on a rounded Box.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="message">The text, bound to the Text.</param>
    /// <returns>The Box.</returns>
    private static Element Banner(ComponentSetup setup, Signal<string> message)
    {
        var box = setup.AddBox(new Rect(16f, 16f, 320f, 48f), Color.White, cornerRadius: 8f);
        box.AddText(new Point(28f, 26f), "", new Font("Segoe UI", 20f), Color.Black).BindContent(message);

        return box;
    }

    /// <summary>Invokes the <see cref="Greet"/> Command by name.</summary>
    /// <returns><see langword="true"/> when the Command's handler ran with the given argument.</returns>
    private static bool InvokeCommand()
    {
        var registry = new CommandRegistry();
        string? greeted = null;
        registry.Register<Greet>(command => greeted = command.Name);

        registry.Invoke("smoke.greet", new(new Dictionary<string, object?> { ["Name"] = "NativeAOT" }));

        return greeted == "NativeAOT";
    }

    /// <summary>Measures the time from the start of this process to the end of its window's first presented frame.</summary>
    /// <param name="timeline">The Frame Timeline of a window that has presented only its first frame.</param>
    /// <returns>The cold start, which includes loading the executable, opening the window and creating its GPU surface.</returns>
    /// <exception cref="InvalidOperationException">The window has presented no frame.</exception>
    private static TimeSpan MeasureColdStart(FrameTimeline timeline)
    {
        if (!timeline.TryGetLatest(out var firstFrame))
            throw new InvalidOperationException("The window has presented no frame to time.");

        // The operating system records when the process was created in wall-clock time, so the age of the process is read
        // together with a Stopwatch timestamp to place that moment on the clock the Frame Timeline uses. The creation time
        // may lag the true start by up to one clock tick, which can only make the cold start look longer, never shorter.
        using var process = Process.GetCurrentProcess();
        var now = Stopwatch.GetTimestamp();
        var age = DateTime.UtcNow - process.StartTime.ToUniversalTime();
        var processStart = now - (long)(age.TotalSeconds * Stopwatch.Frequency);

        return Stopwatch.GetElapsedTime(processStart, firstFrame.PresentedTimestamp);
    }

    /// <summary>Runs the message loop until the window has presented a number of frames.</summary>
    /// <param name="platform">The platform whose messages to handle.</param>
    /// <param name="window">The window to watch.</param>
    /// <param name="frames">The number of frames to wait for.</param>
    /// <returns><see langword="true"/> when the window presented the frames before the timeout.</returns>
    private static bool WaitForFrames(IPlatform platform, Window window, long frames)
    {
        var deadline = Stopwatch.GetTimestamp() + FrameTimeoutSeconds * Stopwatch.Frequency;
        while (Stopwatch.GetTimestamp() < deadline)
        {
            platform.DispatchPending();
            window.Flush();
            if (window.Timeline.FramesPresented >= frames)
                return true;

            Thread.Sleep(1);
        }

        return false;
    }

    /// <summary>Reports a failure.</summary>
    /// <param name="message">What went wrong.</param>
    /// <returns><c>1</c>, the exit code of a failed run.</returns>
    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);

        return 1;
    }
}

/// <summary>Greets someone, so the smoke app can invoke a Command by name.</summary>
/// <param name="Name">The name to greet.</param>
[Command("smoke.greet", Risk = CommandRisk.Safe)]
public sealed partial record Greet(string Name);
