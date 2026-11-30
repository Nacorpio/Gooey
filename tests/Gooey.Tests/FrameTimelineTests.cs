using System.Diagnostics;
using Gooey;
using Gooey.Diagnostics;

/// <summary>Tests that the Frame Timeline records each presented frame on both threads.</summary>
public sealed class FrameTimelineTests
{
    /// <summary>Checks that a window with no presented frame has an empty timeline.</summary>
    [Test]
    public async Task A_window_that_presented_nothing_has_no_latest_frame()
    {
        var platform = new FakePlatform();

        using var window = WindowFrameTests.OpenWindow(platform, new FakeGpuBackend());

        await Assert.That(window.Timeline.TryGetLatest(out _)).IsFalse();
    }

    /// <summary>Checks that each presented frame is recorded, oldest first, with its number.</summary>
    [Test]
    public async Task Each_presented_frame_is_recorded_in_order()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        PresentFrames(platform, window, 2);

        var frames = new FrameRecord[8];
        var count = window.Timeline.CopyRecent(frames);

        await Assert.That(count).IsEqualTo(3);
        await Assert.That(frames[0].FrameNumber).IsEqualTo(1);
        await Assert.That(frames[1].FrameNumber).IsEqualTo(2);
        await Assert.That(frames[2].FrameNumber).IsEqualTo(3);
    }

    /// <summary>Checks that copying into a short span copies only the most recent frames.</summary>
    [Test]
    public async Task Copying_into_a_short_span_keeps_the_most_recent_frames()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        PresentFrames(platform, window, 4);

        var frames = new FrameRecord[2];
        var count = window.Timeline.CopyRecent(frames);

        await Assert.That(count).IsEqualTo(2);
        await Assert.That(frames[0].FrameNumber).IsEqualTo(4);
        await Assert.That(frames[1].FrameNumber).IsEqualTo(5);
    }

    /// <summary>Checks that the timeline keeps only its capacity of frames but counts all of them.</summary>
    [Test]
    public async Task The_timeline_keeps_its_capacity_of_frames_and_counts_all()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        var capacity = window.Timeline.Capacity;
        PresentFrames(platform, window, capacity + 9);

        var frames = new FrameRecord[capacity + 100];
        var count = window.Timeline.CopyRecent(frames);
        window.Timeline.TryGetLatest(out var latest);

        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(capacity + 10);
        await Assert.That(count).IsEqualTo(capacity);
        await Assert.That(frames[0].FrameNumber).IsEqualTo(11);
        await Assert.That(latest.FrameNumber).IsEqualTo(capacity + 10);
    }

    /// <summary>Checks that a steady frame allocates nothing on either thread, and records time on both.</summary>
    [Test]
    public async Task Steady_frames_record_time_and_zero_allocations_on_both_threads()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        PresentFrames(platform, window, 20);

        var frames = new FrameRecord[10];
        var count = window.Timeline.CopyRecent(frames);

        await Assert.That(count).IsEqualTo(10);
        foreach (var frame in frames)
        {
            await Assert.That(frame.UiAllocatedBytes).IsEqualTo(0);
            await Assert.That(frame.RenderAllocatedBytes).IsEqualTo(0);
            await Assert.That(frame.UiTime).IsGreaterThanOrEqualTo(TimeSpan.Zero);
            await Assert.That(frame.RenderTime).IsGreaterThanOrEqualTo(TimeSpan.Zero);
        }
    }

    /// <summary>Checks that each frame records when its presentation finished, in order, so a caller can time the first frame.</summary>
    [Test]
    public async Task Each_frame_records_when_it_was_presented()
    {
        var platform = new FakePlatform();
        var frames = new FrameRecord[2];

        var before = Stopwatch.GetTimestamp();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        PresentFrames(platform, window, 1);
        var after = Stopwatch.GetTimestamp();
        var count = window.Timeline.CopyRecent(frames);

        await Assert.That(count).IsEqualTo(2);
        await Assert.That(frames[0].PresentedTimestamp).IsGreaterThanOrEqualTo(before);
        await Assert.That(frames[1].PresentedTimestamp).IsGreaterThanOrEqualTo(frames[0].PresentedTimestamp);
        await Assert.That(frames[1].PresentedTimestamp).IsLessThanOrEqualTo(after);
    }

    /// <summary>Helper: presents frames by changing the background once per frame.</summary>
    /// <param name="platform">The platform that runs the frames.</param>
    /// <param name="window">The window to change.</param>
    /// <param name="count">The number of frames to present.</param>
    private static void PresentFrames(FakePlatform platform, Window window, int count)
    {
        for (var i = 0; i < count; i++)
        {
            window.Background = new Color(i / (float)count, 0f, 0f);
            platform.RunPendingFrames();
            window.Flush();
        }
    }
}
