using System.Diagnostics;
using Gooey.Platform;
using Gooey.Platform.Windows;
using Gooey.Rendering.D3D12;

namespace Gooey.Smoke;

/// <summary>The NativeAOT smoke app, which CI publishes and runs to prove the packages stay trim- and AOT-clean.</summary>
/// <remarks>
/// <para>
/// The app opens a window that clears to a color on its render thread, checks that it presents its first frame, one
/// frame for a resize and none while idle, then closes it. With <c>--interactive</c> the window stays open until the
/// user closes it.
/// </para>
/// </remarks>
public static class Program
{
    /// <summary>The longest the app waits for a frame, in seconds, so a broken frame loop fails instead of hanging CI.</summary>
    private const int FrameTimeoutSeconds = 30;

    /// <summary>Runs the smoke app.</summary>
    /// <param name="args">The command line; <c>--interactive</c> keeps the window open.</param>
    /// <returns><c>0</c> when the app ran to a clean exit.</returns>
    public static int Main(string[] args)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045))
        {
            Console.WriteLine("Gooey needs Windows 10 22H2 or later.");

            return 1;
        }

        var platform = new Win32Platform();
        using var window = new Window(platform, new Direct3D12Backend(), new WindowOptions("Gooey smoke", new PixelSize(640, 400)))
        {
            Background = new Color(0.16f, 0.38f, 0.72f),
        };

        if (args.Contains("--interactive"))
        {
                platform.Run();
            window.Flush();

            return 0;
        }

        if (!WaitForFrames(platform, window, 1))
            return Fail("The window presented no first frame.");

        window.Resize(new PixelSize(800, 500));
        if (!WaitForFrames(platform, window, 2))
            return Fail("The window presented no frame after a resize.");

        var idleUntil = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 4;
        while (Stopwatch.GetTimestamp() < idleUntil)
        {
            platform.DispatchPending();
            Thread.Sleep(1);
        }

        window.Flush();
        if (window.Timeline.FramesPresented != 2)
            return Fail($"The window presented {window.Timeline.FramesPresented} frames instead of 2.");

        window.Close();
        Console.WriteLine("Gooey smoke app presented 2 frames, none while idle, and ran to a clean exit.");

        return 0;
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
