using System.Diagnostics;
using System.Globalization;
using Gooey.Commands;
using Gooey.Components;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Platform.Windows;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;

namespace Gooey.Smoke;

/// <summary>The NativeAOT smoke app, which CI publishes and runs to prove the packages stay trim- and AOT-clean.</summary>
/// <remarks>
/// <para>
/// The app invokes a Command by name. Then it opens a window that draws a Box and a line of text on its render thread,
/// checks that it presents its first frame, then shows Images of a picture made of its own pixels and of a PNG file it
/// decodes, and replaces and removes them, checking what each frame uploads and holds. It checks one frame for a
/// resize, one for a write to the bound text and none while idle. Last it runs the message loop while Wake-ups of the
/// window's Animation Clock are scheduled, checks that Windows wakes it for each in time without polling, and lets the
/// last one close the window. With <c>--interactive</c> the window shows the Images and stays open until the user
/// closes it.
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

    /// <summary>The number of times the repeating Wake-up runs.</summary>
    internal const int Repeats = 10;

    /// <summary>The time between two runs of the repeating Wake-up, in milliseconds.</summary>
    internal const int RepeatMilliseconds = 40;

    /// <summary>The time the app sleeps while it measures that waiting for a Wake-up is not polling, in milliseconds.</summary>
    internal const int SleepMilliseconds = 1000;

    /// <summary>The most a Wake-up may run after its time, in milliseconds, which is generous so a busy CI runner passes.</summary>
    internal const int LatenessLimitMilliseconds = 1000;

    /// <summary>The number of frames presented once the first frame, the Images, a resize and a write to the text have been shown.</summary>
    internal const int SteadyFrames = 5;

    /// <summary>A PNG file of 8 by 8 pixels in four colors, one of them translucent, in Base64.</summary>
    private const string SwatchPng = "iVBORw0KGgoAAAANSUhEUgAAAAgAAAAICAYAAADED76LAAAAI0lEQVR42mP4f4ThPzJm2DcNFdNBwTO3vP/IGAhOIGM6KAAAwFi3MdxUDgsAAAAASUVORK5CYII=";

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
            AddImages(window);
            platform.Run();
            window.Flush();

            return 0;
        }

        if (!WaitForFrames(platform, window, 1))
            return Fail("The window presented no first frame.");

        var coldStart = MeasureColdStart(window.Timeline);
        Console.WriteLine(ColdStartPrefix + coldStart.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture));

        // The check runs after the cold start is measured, so loading a Theme is not part of it.
        if (!LoadTheme())
            return Fail("Loading a Theme from JSON did not give the Token values of the file, or did not reject an invalid Theme.");

        if (ShowImages(platform, window) is { } imageFailure)
            return Fail(imageFailure);

        window.Resize(new PixelSize(800, 500));
        if (!WaitForFrames(platform, window, 4))
            return Fail("The window presented no frame after a resize.");

        message.Value = "Gooey binds Signals without reflection ★ 中文";
        if (!WaitForFrames(platform, window, SteadyFrames))
            return Fail("The window presented no frame after a write to a bound Signal.");

        var idleUntil = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 4;
        while (Stopwatch.GetTimestamp() < idleUntil)
        {
            platform.DispatchPending();
            Thread.Sleep(1);
        }

        window.Flush();
        if (window.Timeline.FramesPresented != SteadyFrames)
            return Fail($"The window presented {window.Timeline.FramesPresented} frames instead of {SteadyFrames}.");

        if (RunWakeUps(platform, window, message) is { } failure)
            return Fail(failure);

        Console.WriteLine("Gooey smoke app invoked a Command, drew a Box, a line of text and Images, bound a Signal, presented 6 frames and none while idle, woke up on time, and ran to a clean exit.");

        return 0;
    }

    /// <summary>Adds an Image of a picture made of pixels and two of a decoded PNG file.</summary>
    /// <param name="window">The window.</param>
    /// <returns>The Image of the pixels, and the picture of the file.</returns>
    private static (Image Pixels, Picture Decoded) AddImages(Window window)
    {
        var pixels = new Rgba32[64 * 64];
        for (var i = 0; i < pixels.Length; i++)
            pixels[i] = new Rgba32((byte)(i % 64 * 4), (byte)(i / 64 * 4), 160, 255);

        var decoded = window.Environment.Get<IPictureDecoder>().Decode(Convert.FromBase64String(SwatchPng));
        var image = window.AddImage(new Rect(16f, 80f, 96f, 96f), new Picture(new PixelSize(64, 64), pixels), cornerRadius: 16f);
        window.AddImage(new Rect(128f, 80f, 96f, 96f), decoded, cornerRadius: 48f);
        window.AddImage(new Rect(240f, 80f, 4f, 4f), decoded);

        return (image, decoded);
    }

    /// <summary>Shows Images, then replaces the pixels of one picture and removes the Image of the other, and checks what each frame uploads and holds.</summary>
    /// <param name="platform">The platform whose messages to handle.</param>
    /// <param name="window">The window, which has presented its first frame.</param>
    /// <returns>What went wrong, or <see langword="null"/> when both frames did as they should.</returns>
    private static string? ShowImages(IPlatform platform, Window window)
    {
        var (image, decoded) = AddImages(window);
        if (!WaitForFrames(platform, window, 2))
            return "The window presented no frame after Images were added.";

        if (!window.Timeline.TryGetLatest(out var shown) || shown.Pictures is not { Uploads: 2, Textures: 2 })
            return $"Showing two pictures gave {shown.Pictures}.";

        var replacement = new Rgba32[decoded.Size.Width * decoded.Size.Height];
        Array.Fill(replacement, new Rgba32(255, 255, 255, 255));
        decoded.SetPixels(replacement);
        image.Remove();
        if (!WaitForFrames(platform, window, 3))
            return "The window presented no frame after the pixels of a picture were replaced.";

        if (!window.Timeline.TryGetLatest(out var changed) || changed.Pictures is not { Uploads: 1, Textures: 1 })
            return $"Replacing one picture and removing the other gave {changed.Pictures}.";

        return null;
    }

    /// <summary>Runs the message loop of Windows while Wake-ups are scheduled, until the last one closes the window.</summary>
    /// <param name="platform">The platform whose message loop to run.</param>
    /// <param name="window">The window, which has presented its steady frames and has nothing left to do.</param>
    /// <param name="message">The Signal bound to the text of the window.</param>
    /// <returns>What went wrong, or <see langword="null"/> when every Wake-up ran as it should.</returns>
    private static string? RunWakeUps(IPlatform platform, Window window, Signal<string> message)
    {
        // The message loop sleeps until a Wake-up is due, so a broken wait would hang instead of failing a check.
        using var watchdog = new Timer(
            static _ => Environment.Exit(Fail("The message loop did not wake up for a Wake-up.")),
            null,
            TimeSpan.FromSeconds(FrameTimeoutSeconds),
            Timeout.InfiniteTimeSpan);
        var check = new WakeUpCheck(window, message);
        window.AnimationClock.Schedule(TimeSpan.FromMilliseconds(RepeatMilliseconds), check, static (check, wakeUp) => check.Repeat(wakeUp));

        platform.Run();

        return check.Failure ?? (check.IsComplete ? null : "The message loop ended before the last Wake-up ran.");
    }

    /// <summary>A Component that shows a line of text on a rounded Box.</summary>
    /// <param name="setup">The setup.</param>
    /// <param name="message">The text, bound to the Text.</param>
    /// <returns>The Box.</returns>
    private static Element Banner(ComponentSetup setup, Signal<string> message)
    {
        var box = setup.AddBox(new Rect(16f, 16f, 320f, 48f), Color.White, cornerRadius: 8f);
        box.AddText(new Point(12f, 10f), "", new Font("Segoe UI", 20f), Color.Black).BindContent(message);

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

    /// <summary>Loads a Theme from JSON, and an invalid one, and makes the schema, which must all work without reflection.</summary>
    /// <returns><see langword="true"/> when the valid Theme sets its Token, the invalid one falls back with a message that names the Token, the schema lists the Token, the Gooey Theme loads and differs between Theme Variants, and a Theme file is watched only where Hot Reload is on.</returns>
    private static bool LoadTheme()
    {
        var registry = new TokenRegistry();
        var radius = registry.Declare("radius.md", 6f, "The corner radius of most Components.");
        var accent = registry.Declare("color.accent", new Color(0.18f, 0.49f, 0.2f), "The color of the one accent.");
        var loader = new ThemeLoader(registry);

        var valid = loader.Load("""{ "tokens": { "radius.md": 10, "color.accent": "#2E7D32" } }""");
        var invalid = loader.Load("""{ "tokens": { "radius.mdd": 10 } }""");

        using var watcher = ThemeFileWatcher.Watch(Path.Combine(Path.GetTempPath(), "gooey-smoke.theme.json"), loader, new Signal<Theme>(valid.Theme));

        return (watcher is null) != HotReload.IsSupported && valid.IsValid && valid.Theme.Get(radius) == 10f && valid.Theme.Get(accent) == CssColor.ParseColor("#2E7D32")
            && !invalid.IsValid && invalid.Messages[0].Contains("radius.mdd", StringComparison.Ordinal) && invalid.Theme.Get(radius) == 6f
            && ThemeSchema.Generate(registry).Contains("color.accent", StringComparison.Ordinal)
            && GooeyTheme.Load().IsValid && GooeyTheme.Theme.Get(GooeyTokens.Accent, ThemeVariant.Dark) != GooeyTheme.Theme.Get(GooeyTokens.Accent, ThemeVariant.HighContrast);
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

/// <summary>The Wake-ups the smoke app runs, one after another, and what they found.</summary>
/// <param name="window">The window whose Animation Clock runs them.</param>
/// <param name="message">The Signal bound to the text of the window.</param>
internal sealed class WakeUpCheck(Window window, Signal<string> message)
{
    /// <summary>The number of times the repeating Wake-up has run.</summary>
    private int _runs;

    /// <summary>The longest time a repeating Wake-up ran after it was due.</summary>
    private TimeSpan _latest;

    /// <summary>The processor time of the process when the app went to sleep.</summary>
    private TimeSpan _processorTime;

    /// <summary>Gets what went wrong, or <see langword="null"/> when nothing has.</summary>
    public string? Failure { get; private set; }

    /// <summary>Gets whether the last Wake-up has run.</summary>
    public bool IsComplete { get; private set; }

    /// <summary>Checks that a Wake-up that changes nothing ran in time, and repeats it, then goes to sleep.</summary>
    /// <param name="wakeUp">The repeating Wake-up.</param>
    public void Repeat(WakeUp wakeUp)
    {
        var lateness = window.AnimationClock.Now - wakeUp.Due;
        if (lateness < TimeSpan.Zero)
        {
            End($"A Wake-up ran {-lateness.TotalMilliseconds:F3} ms before its time.");
            return;
        }

        if (lateness > _latest)
            _latest = lateness;

        if (++_runs < Program.Repeats)
        {
            wakeUp.ScheduleAt(wakeUp.Due + TimeSpan.FromMilliseconds(Program.RepeatMilliseconds));
            return;
        }

        if (window.Timeline.FramesPresented != Program.SteadyFrames)
        {
            End($"Wake-ups that changed nothing left {window.Timeline.FramesPresented} frames instead of {Program.SteadyFrames}.");
            return;
        }

        if (_latest > TimeSpan.FromMilliseconds(Program.LatenessLimitMilliseconds))
        {
            End($"A Wake-up ran {_latest.TotalMilliseconds:F0} ms after its time.");
            return;
        }

        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Latest of {_runs} Wake-ups (ms after its time): {_latest.TotalMilliseconds:F3}"));
        _processorTime = ReadProcessorTime();
        window.AnimationClock.Schedule(TimeSpan.FromMilliseconds(Program.SleepMilliseconds), this, static (check, _) => check.Change());
    }

    /// <summary>Checks that the sleep took little processor time, then changes the text.</summary>
    private void Change()
    {
        var busy = ReadProcessorTime() - _processorTime;
        Console.WriteLine(string.Create(CultureInfo.InvariantCulture, $"Processor time while waiting {Program.SleepMilliseconds} ms for a Wake-up (ms): {busy.TotalMilliseconds:F3}"));

        // A loop that polled for the time would keep one processor busy for the whole sleep.
        if (busy > TimeSpan.FromMilliseconds(Program.SleepMilliseconds / 2))
        {
            End($"Waiting for a Wake-up took {busy.TotalMilliseconds:F0} ms of processor time.");
            return;
        }

        message.Value = "Gooey wakes up on time";
        window.AnimationClock.Schedule(TimeSpan.FromMilliseconds(Program.RepeatMilliseconds), this, static (check, _) => check.Finish());
    }

    /// <summary>Checks that the change a Wake-up made was presented, then closes the window.</summary>
    private void Finish()
    {
        window.Flush();
        if (window.Timeline.FramesPresented != Program.SteadyFrames + 1)
        {
            End($"The window presented {window.Timeline.FramesPresented} frames instead of {Program.SteadyFrames + 1} after a Wake-up changed the text.");
            return;
        }

        IsComplete = true;
        window.Close();
    }

    /// <summary>Keeps a failure and closes the window, which ends the message loop.</summary>
    /// <param name="failure">What went wrong.</param>
    private void End(string failure)
    {
        Failure = failure;
        window.Close();
    }

    /// <summary>Gets the processor time this process has used.</summary>
    /// <returns>The processor time of every thread.</returns>
    private static TimeSpan ReadProcessorTime()
    {
        using var process = Process.GetCurrentProcess();

        return process.TotalProcessorTime;
    }
}

/// <summary>Greets someone, so the smoke app can invoke a Command by name.</summary>
/// <param name="Name">The name to greet.</param>
[Command("smoke.greet", Risk = CommandRisk.Safe)]
public sealed partial record Greet(string Name);
