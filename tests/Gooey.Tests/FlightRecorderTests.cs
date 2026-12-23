using Gooey;
using Gooey.Diagnostics;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Flight Recorder saves the frames that led up to a missed frame, once per burst, off the frame threads, within a limit of files.</summary>
public sealed class FlightRecorderTests
{
    /// <summary>The longest a test waits for a file.</summary>
    private static readonly TimeSpan _timeout = TimeSpan.FromSeconds(20);

    /// <summary>Checks that a frame over budget is saved with the frames before it, and is marked as missed.</summary>
    [Test]
    public async Task A_missed_frame_is_saved_with_the_frames_before_it()
    {
        using var folder = new TempFolder();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        Render(scene, box, 1);
        Render(scene, box, 2);
        using var recorder = new FlightRecorder(scene.Window.Timeline, Options(folder) with { FrameBudget = TimeSpan.FromTicks(1) });
        var saved = Expect(recorder);

        Render(scene, box, 3);
        var recording = FlightRecording.Read(await saved);

        await Assert.That(recording.Frames.Count).IsGreaterThanOrEqualTo(3);
        await Assert.That(recording.Frames[^1].Missed).IsTrue();
        await Assert.That(recording.Frames[0].Missed).IsTrue();
        await Assert.That(recording.Frames[0].Record.FrameNumber).IsEqualTo(1);
        await Assert.That(recording.FrameBudget).IsEqualTo(TimeSpan.FromTicks(1));
    }

    /// <summary>Checks that frames inside the budget save nothing.</summary>
    [Test]
    public async Task Frames_within_the_budget_save_nothing()
    {
        using var folder = new TempFolder();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        using (var recorder = new FlightRecorder(scene.Window.Timeline, Options(folder) with { FrameBudget = TimeSpan.FromHours(1) }))
        {
            for (var i = 1; i <= 5; i++)
                Render(scene, box, i);
        }

        await Assert.That(Directory.Exists(folder.Path) ? Directory.GetFiles(folder.Path).Length : 0).IsEqualTo(0);
    }

    /// <summary>Checks that frames that miss within the settling time go into one file.</summary>
    [Test]
    public async Task A_burst_of_missed_frames_is_saved_once()
    {
        using var folder = new TempFolder();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        using var recorder = new FlightRecorder(scene.Window.Timeline, Options(folder) with { FrameBudget = TimeSpan.FromTicks(1), Settle = TimeSpan.FromSeconds(2) });
        var saved = Expect(recorder);

        for (var i = 1; i <= 4; i++)
            Render(scene, box, i);
        var recording = FlightRecording.Read(await saved);

        await Assert.That(recording.Frames.Count(static frame => frame.Missed)).IsEqualTo(4);
        await Assert.That(Directory.GetFiles(folder.Path).Length).IsEqualTo(1);
    }

    /// <summary>Checks that a file reaches back no further than the duration before the first miss.</summary>
    [Test]
    public async Task A_file_reaches_back_only_as_far_as_the_duration()
    {
        using var folder = new TempFolder();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        Render(scene, box, 1);
        Render(scene, box, 2);
        Thread.Sleep(400);
        using var recorder = new FlightRecorder(scene.Window.Timeline, Options(folder) with { FrameBudget = TimeSpan.FromTicks(1), Duration = TimeSpan.FromMilliseconds(100) });
        var saved = Expect(recorder);

        Render(scene, box, 3);
        var recording = FlightRecording.Read(await saved);

        await Assert.That(string.Join(',', recording.Frames.Select(static frame => frame.Record.FrameNumber))).IsEqualTo("3");
    }

    /// <summary>Checks that the oldest files are deleted beyond the limit.</summary>
    [Test]
    public async Task The_oldest_files_are_deleted_beyond_the_limit()
    {
        using var folder = new TempFolder();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        using var recorder = new FlightRecorder(scene.Window.Timeline, Options(folder) with { FrameBudget = TimeSpan.FromTicks(1), MaxFiles = 2 });
        var paths = new List<string>();

        for (var i = 1; i <= 3; i++)
        {
            var saved = Expect(recorder);
            Render(scene, box, i);
            paths.Add(saved.GetAwaiter().GetResult());
        }

        var files = Directory.GetFiles(folder.Path);
        await Assert.That(files.Length).IsEqualTo(2);
        await Assert.That(File.Exists(paths[0])).IsFalse();
        await Assert.That(File.Exists(paths[2])).IsTrue();
    }

    /// <summary>Checks that a window with the option saves, and that a miss waiting to be saved is saved when the window is disposed.</summary>
    [Test]
    public async Task A_window_saves_a_waiting_miss_when_it_is_disposed()
    {
        using var folder = new TempFolder();
        var scene = new FakeFontScene(new RecordingGpuBackend(), flightRecorder: Options(folder) with { FrameBudget = TimeSpan.FromTicks(1), Settle = TimeSpan.FromMinutes(10) });
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        Render(scene, box, 1);

        scene.Dispose();

        await Assert.That(Directory.GetFiles(folder.Path).Length).IsEqualTo(1);
    }

    /// <summary>Checks that the input latency of a frame is written to the file and read back.</summary>
    [Test]
    public async Task A_file_holds_the_input_latency_of_each_frame()
    {
        using var folder = new TempFolder();
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        scene.Window.Root.AddBehavior(new FlipsOnKey(box));
        Render(scene, box, 1);
        using var recorder = new FlightRecorder(scene.Window.Timeline, Options(folder) with { FrameBudget = TimeSpan.FromTicks(1) });
        var saved = Expect(recorder);

        scene.PressKey(Key.A);
        Thread.Sleep(30);
        scene.RenderFrames();
        var recording = FlightRecording.Read(await saved);
        scene.Window.Timeline.TryGetLatest(out var latest);

        await Assert.That(latest.InputLatency).IsGreaterThanOrEqualTo(TimeSpan.FromMilliseconds(30));
        await Assert.That(recording.Frames[^1].Record.InputLatency).IsEqualTo(latest.InputLatency);
        await Assert.That(recording.Frames[0].Record.InputLatency).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Checks that a file saved before frames held their input latency still reads, with no latency.</summary>
    [Test]
    public async Task A_file_without_input_latency_reads_with_none()
    {
        var json = """
            { "version": 1, "savedAt": "2026-01-01T00:00:00+00:00", "frameBudgetTicks": 1, "frames": [
              { "frameNumber": 1, "missed": true, "uiTicks": 5, "uiAllocatedBytes": 0, "renderTicks": 5, "renderAllocatedBytes": 0,
                "presentedTimestamp": 9, "shapedTextElements": 0,
                "pictures": { "uploads": 0, "uploadedBytes": 0, "textures": 0, "textureBytes": 0, "stagingBytes": 0 },
                "glyphs": { "rasterized": 0, "evicted": 0, "uploadedBytes": 0, "extraPasses": 0, "pages": 0, "textureBytes": 0, "stagingBytes": 0 } } ] }
            """u8;

        var recording = FlightRecording.Parse(json);

        await Assert.That(recording.Frames[0].Record.InputLatency).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Checks that a file with a version the reader does not know, or that is no recording, is refused.</summary>
    [Test]
    public async Task A_file_that_is_not_a_known_recording_is_refused()
    {
        await Assert.That(() => FlightRecording.Parse("{\"version\":99}"u8)).Throws<InvalidDataException>();
        await Assert.That(() => FlightRecording.Parse("[]"u8)).Throws<InvalidDataException>();
        await Assert.That(() => FlightRecording.Parse("not json"u8)).Throws<InvalidDataException>();
    }

    /// <summary>Checks that a timeline has one recorder, and that options that cannot work are refused.</summary>
    [Test]
    public async Task A_timeline_has_one_recorder_and_bad_options_are_refused()
    {
        using var folder = new TempFolder();
        var timeline = new FrameTimeline();
        using var recorder = new FlightRecorder(timeline, new FlightRecorderOptions(folder.Path));

        await Assert.That(() => new FlightRecorder(timeline, new FlightRecorderOptions(folder.Path))).Throws<InvalidOperationException>();
        await Assert.That(() => new FlightRecorder(new FrameTimeline(), new FlightRecorderOptions(folder.Path) { MaxFiles = 0 })).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new FlightRecorder(new FrameTimeline(), new FlightRecorderOptions(""))).Throws<ArgumentException>();
    }

    /// <summary>Checks that a folder that cannot be written is reported and does not stop the window.</summary>
    [Test]
    public async Task A_save_that_fails_is_reported_and_the_window_goes_on()
    {
        using var folder = new TempFolder();
        Directory.CreateDirectory(folder.Path);
        var blocker = Path.Combine(folder.Path, "blocker");
        File.WriteAllText(blocker, "a file where the folder should be");
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        using var recorder = new FlightRecorder(scene.Window.Timeline, new FlightRecorderOptions(Path.Combine(blocker, "inside")) { FrameBudget = TimeSpan.FromTicks(1), Settle = TimeSpan.FromMilliseconds(20) });

        Render(scene, box, 1);
        var deadline = DateTime.UtcNow + _timeout;
        while (recorder.LastError is null && DateTime.UtcNow < deadline)
            Thread.Sleep(10);
        Render(scene, box, 2);

        await Assert.That(recorder.LastError).IsNotNull();
        await Assert.That(scene.Window.Timeline.FramesPresented).IsEqualTo(2L);
    }

    /// <summary>Helper: options with a short settling time.</summary>
    /// <param name="folder">The folder to save in.</param>
    /// <returns>The options.</returns>
    private static FlightRecorderOptions Options(TempFolder folder) => new(folder.Path) { Settle = TimeSpan.FromMilliseconds(20) };

    /// <summary>Helper: waits for the next file a recorder saves.</summary>
    /// <param name="recorder">The recorder.</param>
    /// <returns>The path, available when the file is saved.</returns>
    private static Task<string> Expect(FlightRecorder recorder)
    {
        var source = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        void Handler(string path)
        {
            recorder.Saved -= Handler;
            source.TrySetResult(path);
        }

        recorder.Saved += Handler;

        return source.Task.WaitAsync(_timeout);
    }

    /// <summary>Helper: changes the box and presents one frame.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="box">The box.</param>
    /// <param name="step">Which change to make, so each frame draws something new.</param>
    private static void Render(FakeFontScene scene, Box box, int step)
    {
        box.Fill = new Color(step / 100f, 0f, 0f, 1f);
        scene.RenderFrames();
    }

    /// <summary>Helper: a folder that is deleted when the test ends.</summary>
    private sealed class TempFolder : IDisposable
    {
        /// <summary>Creates the name of a folder that does not exist.</summary>
        public TempFolder() => Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gooey-flight-" + Guid.NewGuid().ToString("N"));

        /// <summary>Gets the path of the folder.</summary>
        public string Path { get; }

        /// <inheritdoc/>
        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, true);
        }
    }

    /// <summary>A Behavior that changes a box when a key is pressed, so the key asks for a frame.</summary>
    /// <param name="box">The box.</param>
    private sealed class FlipsOnKey(Box box) : KeyBehavior
    {
        /// <inheritdoc/>
        protected override void OnKey(in KeyInput key, ref InputContext context) =>
            box.Fill = box.Fill == Color.Black ? Color.White : Color.Black;
    }
}
