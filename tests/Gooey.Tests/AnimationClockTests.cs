using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a window's Animation Clock wakes its callers at the times they schedule.</summary>
public sealed class AnimationClockTests
{
    /// <summary>The client size of the test windows.</summary>
    private static readonly PixelSize _size = new(64, 48);

    /// <summary>Checks that each window has an Animation Clock of its own, which its Components read from the Environment.</summary>
    [Test]
    public async Task A_component_reads_the_animation_clock_of_its_window_from_the_environment()
    {
        using var first = Open();
        using var second = Open();
        AnimationClock? read = null;

        first.Window.Mount(
            (setup, _) =>
            {
                read = setup.Environment.Get<AnimationClock>();

                return setup.AddGroup();
            },
            0);

        await Assert.That(read).IsSameReferenceAs(first.Window.AnimationClock);
        await Assert.That(second.Window.AnimationClock).IsNotSameReferenceAs(first.Window.AnimationClock);
    }

    /// <summary>Checks that a wake-up runs at the first frame at which its time has come, and never before.</summary>
    [Test]
    public async Task A_wake_up_runs_once_its_time_has_come_and_never_before()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var start = clock.Now;
        var ran = new List<TimeSpan>();
        clock.Schedule(Milliseconds(100), ran, (ran, _) => ran.Add(clock.Now - start));

        clock.Step(Milliseconds(100) - TimeSpan.FromTicks(1));
        headless.Window.Invalidate();
        headless.RenderFrames();
        var early = ran.Count;
        clock.Step(TimeSpan.FromTicks(1));
        headless.RenderFrames();
        clock.Step(Milliseconds(500));
        headless.RenderFrames();

        await Assert.That(early).IsEqualTo(0);
        await Assert.That(string.Join(' ', ran)).IsEqualTo($"{Milliseconds(100)}");
    }

    /// <summary>Checks that what a wake-up changes is part of the frame it runs at the start of.</summary>
    [Test]
    public async Task What_a_wake_up_changes_is_presented_in_the_same_frame()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = Open(gpu);
        var box = headless.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        headless.RenderFrames();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        clock.Schedule(Milliseconds(100), box, static (box, _) => box.Fill = Color.White);

        clock.Step(Milliseconds(100));
        headless.RenderFrames();
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(3);
        await Assert.That(gpu.LastFrame.Quads.Span[0].Color).IsEqualTo(Color.White);
    }

    /// <summary>Checks that a paused clock keeps its time, and that only stepping moves it.</summary>
    [Test]
    public async Task A_paused_clock_moves_only_when_it_is_stepped()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var clock = headless.Window.AnimationClock;
        time.Advance(Milliseconds(40));
        clock.Pause();

        time.Advance(Milliseconds(1000));
        var paused = clock.Now;
        clock.Step(Milliseconds(5));
        var stepped = clock.Now;
        clock.Resume();
        time.Advance(Milliseconds(2));

        await Assert.That(paused).IsEqualTo(Milliseconds(40));
        await Assert.That(stepped).IsEqualTo(Milliseconds(45));
        await Assert.That(clock.Now).IsEqualTo(Milliseconds(47));
        await Assert.That(clock.IsPaused).IsFalse();
    }

    /// <summary>Checks that a running clock is stepped by nobody, and that no clock steps backwards.</summary>
    [Test]
    public async Task Only_a_paused_clock_can_be_stepped_and_only_forwards()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;

        await Assert.That(() => clock.Step(Milliseconds(1))).Throws<InvalidOperationException>();
        clock.Pause();
        await Assert.That(() => clock.Step(Milliseconds(-1))).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that the window asks its platform to wait for the earliest wake-up, and runs wake-ups in the order they are due.</summary>
    [Test]
    public async Task The_platform_waits_for_the_earliest_wake_up()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var clock = headless.Window.AnimationClock;
        var ran = new List<string>();
        var idle = headless.Platform.TimeUntilNextWake;
        clock.Schedule(Milliseconds(300), ran, static (ran, _) => ran.Add("c"));
        clock.Schedule(Milliseconds(100), ran, static (ran, _) => ran.Add("a"));
        clock.Schedule(Milliseconds(200), ran, static (ran, _) => ran.Add("b"));

        var first = headless.Platform.TimeUntilNextWake;
        time.Advance(Milliseconds(100));
        headless.RenderFrames();
        var afterFirst = string.Join(' ', ran);
        var second = headless.Platform.TimeUntilNextWake;
        time.Advance(Milliseconds(200));
        headless.RenderFrames();

        await Assert.That(idle).IsNull();
        await Assert.That(first).IsEqualTo(Milliseconds(100));
        await Assert.That(afterFirst).IsEqualTo("a");
        await Assert.That(second).IsEqualTo(Milliseconds(100));
        await Assert.That(string.Join(' ', ran)).IsEqualTo("a b c");
        await Assert.That(headless.Platform.TimeUntilNextWake).IsNull();
    }

    /// <summary>Checks that a frame that runs before a wake-up is due leaves it scheduled and waits for the rest of its time.</summary>
    [Test]
    public async Task A_frame_that_runs_early_waits_for_the_rest_of_the_time()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var ran = new List<string>();
        headless.Window.AnimationClock.Schedule(Milliseconds(100), ran, static (ran, _) => ran.Add("a"));

        time.Advance(Milliseconds(60));
        headless.Window.Invalidate();
        headless.RenderFrames();

        await Assert.That(ran).IsEmpty();
        await Assert.That(headless.Platform.TimeUntilNextWake).IsEqualTo(Milliseconds(40));
    }

    /// <summary>Checks that a running headless platform sleeps while there is nothing to do, and wakes for a write from another thread.</summary>
    [Test]
    public async Task A_running_headless_platform_sleeps_until_there_is_something_to_do()
    {
        using var ready = new ManualResetEventSlim();
        Signal<int>? stop = null;
        var ran = 0;
        var ui = new Thread(() =>
        {
            using var headless = Open();
            var signal = new Signal<int>(0);
            using var subscription = signal.Subscribe(headless.Window, (window, _) => window.AnimationClock.Schedule(
                TimeSpan.Zero,
                window,
                (window, _) =>
                {
                    ran++;
                    window.Close();
                }));
            stop = signal;
            ready.Set();

            headless.Platform.Run();
        })
        {
            IsBackground = true,
        };
        ui.Start();
        ready.Wait();

        var slept = SpinWait.SpinUntil(() => (ui.ThreadState & ThreadState.WaitSleepJoin) != 0, TimeSpan.FromSeconds(10));
        stop!.Value = 1;
        var returned = ui.Join(TimeSpan.FromSeconds(10));

        await Assert.That(slept).IsTrue();
        await Assert.That(returned).IsTrue();
        await Assert.That(ran).IsEqualTo(1);
    }

    /// <summary>Checks that a cancelled wake-up does not run, and that the window then waits for nothing and presents nothing.</summary>
    [Test]
    public async Task A_cancelled_wake_up_does_not_run_and_leaves_the_window_idle()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var ran = new List<string>();
        var wakeUp = headless.Window.AnimationClock.Schedule(Milliseconds(100), ran, static (ran, _) => ran.Add("a"));
        var scheduled = wakeUp.IsScheduled;

        wakeUp.Cancel();
        wakeUp.Cancel();
        var waiting = headless.Platform.TimeUntilNextWake;
        time.Advance(Milliseconds(200));
        headless.RenderFrames();

        await Assert.That(scheduled).IsTrue();
        await Assert.That(wakeUp.IsScheduled).IsFalse();
        await Assert.That(waiting).IsNull();
        await Assert.That(ran).IsEmpty();
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that scheduling a wake-up again replaces its time, and that it can be scheduled after a cancel or a run.</summary>
    [Test]
    public async Task A_wake_up_scheduled_again_runs_once_at_its_new_time()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var clock = headless.Window.AnimationClock;
        var ran = new List<TimeSpan>();
        var wakeUp = clock.CreateWakeUp(ran, (ran, _) => ran.Add(clock.Now));
        var created = wakeUp.IsScheduled;

        wakeUp.Schedule(Milliseconds(100));
        wakeUp.Schedule(Milliseconds(300));
        var waiting = headless.Platform.TimeUntilNextWake;
        time.Advance(Milliseconds(100));
        headless.RenderFrames();
        time.Advance(Milliseconds(200));
        headless.RenderFrames();
        wakeUp.ScheduleAt(Milliseconds(350));
        time.Advance(Milliseconds(100));
        headless.RenderFrames();

        await Assert.That(created).IsFalse();
        await Assert.That(waiting).IsEqualTo(Milliseconds(300));
        await Assert.That(string.Join(' ', ran)).IsEqualTo($"{Milliseconds(300)} {Milliseconds(400)}");
        await Assert.That(wakeUp.Due).IsEqualTo(Milliseconds(350));
    }

    /// <summary>Checks that a wake-up that repeats from the time it was due keeps its rhythm, and catches up one run a frame.</summary>
    [Test]
    public async Task A_repeating_wake_up_runs_at_most_once_a_frame()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var start = clock.Now;
        var ran = new List<TimeSpan>();
        var wakeUp = clock.CreateWakeUp(ran, (ran, wakeUp) =>
        {
            ran.Add(wakeUp.Due - start);
            if (ran.Count < 10)
                wakeUp.ScheduleAt(wakeUp.Due + Milliseconds(100));
        });
        wakeUp.Schedule(Milliseconds(100));

        clock.Step(Milliseconds(350));
        headless.RenderFrames();
        var first = ran.Count;
        headless.RenderFrames();
        headless.RenderFrames();
        headless.RenderFrames();

        await Assert.That(first).IsEqualTo(1);
        await Assert.That(string.Join(' ', ran)).IsEqualTo($"{Milliseconds(100)} {Milliseconds(200)} {Milliseconds(300)}");
        await Assert.That(wakeUp.IsScheduled).IsTrue();
        await Assert.That(headless.Platform.TimeUntilNextWake).IsNull();
    }

    /// <summary>Checks that a wake-up can cancel or postpone another that is due at the same frame.</summary>
    [Test]
    public async Task A_wake_up_can_cancel_or_postpone_another_that_is_due_in_the_same_frame()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var ran = new List<string>();
        var cancelled = clock.CreateWakeUp(ran, static (ran, _) => ran.Add("cancelled"));
        var postponed = clock.CreateWakeUp(ran, static (ran, _) => ran.Add("postponed"));
        clock.Schedule(Milliseconds(1), (cancelled, postponed), static (others, _) =>
        {
            others.cancelled.Cancel();
            others.postponed.Schedule(Milliseconds(100));
        });
        cancelled.Schedule(Milliseconds(2));
        postponed.Schedule(Milliseconds(2));

        clock.Step(Milliseconds(10));
        headless.RenderFrames();
        var first = ran.Count;
        clock.Step(Milliseconds(100));
        headless.RenderFrames();

        await Assert.That(first).IsEqualTo(0);
        await Assert.That(string.Join(' ', ran)).IsEqualTo("postponed");
    }

    /// <summary>Checks that a disposed wake-up never runs again, even when it is scheduled once more.</summary>
    [Test]
    public async Task A_disposed_wake_up_never_runs()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var ran = new List<string>();
        var wakeUp = clock.Schedule(Milliseconds(1), ran, static (ran, _) => ran.Add("a"));

        wakeUp.Dispose();
        wakeUp.Schedule(Milliseconds(1));
        wakeUp.ScheduleAt(TimeSpan.Zero);
        wakeUp.Dispose();
        clock.Step(Milliseconds(10));
        headless.RenderFrames();

        await Assert.That(wakeUp.IsScheduled).IsFalse();
        await Assert.That(ran).IsEmpty();
    }

    /// <summary>Checks that a negative delay is refused.</summary>
    [Test]
    public async Task A_negative_delay_is_refused()
    {
        using var headless = Open();
        var wakeUp = headless.Window.AnimationClock.CreateWakeUp(0, static (_, _) => { });

        await Assert.That(() => wakeUp.Schedule(Milliseconds(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => headless.Window.AnimationClock.CreateWakeUp<int>(0, null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks that unmounting a Component cancels the wake-ups it created, however often they were scheduled since, and leaves the others.</summary>
    [Test]
    public async Task Unmounting_a_component_cancels_the_wake_ups_it_scheduled()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var ran = new List<string>();
        headless.Window.AnimationClock.Schedule(Milliseconds(300), ran, static (ran, _) => ran.Add("app"));
        WakeUp? repeating = null;
        var component = headless.Window.Mount(
            (setup, ran) =>
            {
                var clock = setup.Environment.Get<AnimationClock>();
                repeating = clock.Schedule(Milliseconds(100), ran, static (ran, wakeUp) =>
                {
                    ran.Add("repeating");
                    wakeUp.ScheduleAt(wakeUp.Due + Milliseconds(100));
                });
                clock.Schedule(Milliseconds(200), ran, static (ran, _) => ran.Add("once"));

                return setup.AddGroup();
            },
            ran);
        time.Advance(Milliseconds(100));
        headless.RenderFrames();

        component.Remove();
        repeating!.Schedule(Milliseconds(10));
        var waiting = headless.Platform.TimeUntilNextWake;
        time.Advance(Milliseconds(500));
        headless.RenderFrames();

        await Assert.That(repeating.IsScheduled).IsFalse();
        await Assert.That(waiting).IsEqualTo(Milliseconds(200));
        await Assert.That(string.Join(' ', ran)).IsEqualTo("repeating app");
    }

    /// <summary>Checks that a wake-up whose work removes its own Component is not scheduled again.</summary>
    [Test]
    public async Task A_wake_up_that_removes_its_own_component_ends_with_it()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var runs = 0;
        Element mounted = default;
        mounted = headless.Window.Mount(
            (setup, _) =>
            {
                var group = setup.AddGroup();
                setup.Environment.Get<AnimationClock>().Schedule(Milliseconds(100), 0, (_, wakeUp) =>
                {
                    runs++;
                    mounted.Remove();
                    wakeUp.Schedule(Milliseconds(100));
                });

                return group;
            },
            0);

        time.Advance(Milliseconds(100));
        headless.RenderFrames();

        await Assert.That(runs).IsEqualTo(1);
        await Assert.That(headless.Platform.TimeUntilNextWake).IsNull();
    }

    /// <summary>Checks that closing a window cancels the wake-ups of its Components.</summary>
    [Test]
    public async Task Closing_the_window_cancels_the_wake_ups_of_its_components()
    {
        using var headless = Open();
        WakeUp? wakeUp = null;
        headless.Window.Mount(
            (setup, _) =>
            {
                wakeUp = setup.Environment.Get<AnimationClock>().Schedule(Milliseconds(100), 0, static (_, _) => { });

                return setup.AddGroup();
            },
            0);

        headless.Window.Close();

        await Assert.That(wakeUp!.IsScheduled).IsFalse();
    }

    /// <summary>Checks that a slowed clock counts time at its rate, and that the platform waits in real time for the next wake-up.</summary>
    [Test]
    public async Task A_slowed_clock_counts_time_at_its_rate()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var clock = headless.Window.AnimationClock;
        var ran = new List<TimeSpan>();
        clock.Schedule(Milliseconds(100), ran, (ran, _) => ran.Add(clock.Now));
        time.Advance(Milliseconds(40));

        clock.Rate = 0.25;
        var slowed = headless.Platform.TimeUntilNextWake;
        time.Advance(Milliseconds(239));
        headless.RenderFrames();
        var early = ran.Count;
        time.Advance(Milliseconds(1));
        headless.RenderFrames();
        clock.Rate = 2;
        time.Advance(Milliseconds(10));

        await Assert.That(slowed).IsEqualTo(Milliseconds(240));
        await Assert.That(early).IsEqualTo(0);
        await Assert.That(string.Join(' ', ran)).IsEqualTo($"{Milliseconds(100)}");
        await Assert.That(clock.Now).IsEqualTo(Milliseconds(120));
    }

    /// <summary>Checks that the rate of a paused clock applies once it runs on, and that it does not scale a step.</summary>
    [Test]
    public async Task The_rate_of_a_paused_clock_applies_when_it_runs_on()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var clock = headless.Window.AnimationClock;
        clock.Pause();

        clock.Rate = 0.5;
        clock.Step(Milliseconds(10));
        var stepped = clock.Now;
        clock.Resume();
        time.Advance(Milliseconds(10));

        await Assert.That(stepped).IsEqualTo(Milliseconds(10));
        await Assert.That(clock.Now).IsEqualTo(Milliseconds(15));
    }

    /// <summary>Checks that a rate that would stop the clock or run it backwards is refused.</summary>
    [Test]
    [Arguments(0d)]
    [Arguments(-1d)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task A_rate_that_is_not_a_positive_number_is_refused(double rate)
    {
        using var headless = Open();

        await Assert.That(() => headless.Window.AnimationClock.Rate = rate).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that a wake-up runs after the Signal writes queued for its frame were applied, even when applying one threw.</summary>
    [Test]
    public async Task A_wake_up_runs_after_the_queued_writes_of_its_frame_even_when_one_throws()
    {
        using var headless = Open();
        var signal = new Signal<int>(0);
        using var subscription = signal.Subscribe(signal, static (_, _) => throw new InvalidOperationException("Subscriber failed."));
        var read = new List<int>();
        var clock = headless.Window.AnimationClock;
        clock.Schedule(TimeSpan.Zero, read, (read, _) =>
        {
            read.Add(signal.Value);
            throw new InvalidOperationException("Wake-up failed.");
        });
        var writer = new Thread(() => signal.Value = 5);
        writer.Start();
        writer.Join();

        var thrown = Catch(headless.RenderFrames);

        await Assert.That(string.Join(' ', read)).IsEqualTo("5");
        await Assert.That(thrown).IsTypeOf<AggregateException>();
        await Assert.That(string.Join(' ', ((AggregateException)thrown!).InnerExceptions.Select(static exception => exception.Message)))
            .IsEqualTo("Subscriber failed. Wake-up failed.");
    }

    /// <summary>Checks that a wake-up that throws stops neither the others nor the frame, and that the clock goes on afterwards.</summary>
    [Test]
    public async Task A_wake_up_that_throws_stops_neither_the_others_nor_the_frame()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = Open(gpu);
        var box = headless.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        headless.RenderFrames();
        var clock = headless.Window.AnimationClock;
        clock.Schedule(TimeSpan.Zero, 0, static (_, _) => throw new InvalidOperationException("Wake-up failed."));
        clock.Schedule(TimeSpan.Zero, box, static (box, _) => box.Fill = Color.White);

        var thrown = Catch(headless.RenderFrames);
        headless.Window.Flush();
        var fill = gpu.LastFrame.Quads.Span[0].Color;
        var ran = new List<string>();
        clock.Schedule(TimeSpan.Zero, ran, static (ran, _) => ran.Add("later"));
        headless.RenderFrames();

        await Assert.That(thrown?.Message).IsEqualTo("Wake-up failed.");
        await Assert.That(fill).IsEqualTo(Color.White);
        await Assert.That(string.Join(' ', ran)).IsEqualTo("later");
    }

    /// <summary>Checks that a wake-up that closes the window is the last one to run.</summary>
    [Test]
    public async Task A_wake_up_that_closes_the_window_is_the_last_to_run()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;
        var ran = new List<string>();
        clock.Schedule(TimeSpan.Zero, headless.Window, static (window, _) =>
        {
            window.Background = Color.Black;
            window.Close();
        });
        var next = clock.Schedule(TimeSpan.Zero, ran, static (ran, _) => ran.Add("next"));

        headless.RenderFrames();

        await Assert.That(headless.Window.IsClosed).IsTrue();
        await Assert.That(ran).IsEmpty();
        await Assert.That(next.IsScheduled).IsFalse();
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that a frame that was only asked for to run a wake-up asks the platform for no second one.</summary>
    [Test]
    public async Task What_a_wake_up_changes_asks_for_no_second_frame()
    {
        var platform = new FakePlatform();
        using var window = WindowFrameTests.OpenFirstFrame(platform, new FakeGpuBackend());
        window.AnimationClock.Schedule(TimeSpan.Zero, window, static (window, _) => window.Background = Color.Black);
        platform.LastWindow.ElapseDelay();
        var requests = platform.LastWindow.FrameRequests;

        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(platform.LastWindow.FrameRequests).IsEqualTo(requests);
        await Assert.That(window.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that a wake-up that changes nothing presents no frame.</summary>
    [Test]
    public async Task A_wake_up_that_changes_nothing_presents_no_frame()
    {
        using var headless = Open();
        var clock = headless.Window.AnimationClock;
        clock.Pause();
        var ran = new List<string>();
        clock.Schedule(Milliseconds(100), ran, static (ran, _) => ran.Add("a"));

        clock.Step(Milliseconds(100));
        headless.RenderFrames();

        await Assert.That(string.Join(' ', ran)).IsEqualTo("a");
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that a window with no wake-up and no change presents no frame and waits for nothing, however much time passes.</summary>
    [Test]
    public async Task A_window_with_no_wake_up_and_no_change_presents_no_frames()
    {
        var time = new ManualTimeProvider();
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), _size, time: time);
        headless.RenderFrames();

        var waiting = headless.Platform.TimeUntilNextWake;
        for (var i = 0; i < 100; i++)
        {
            time.Advance(TimeSpan.FromHours(1));
            headless.RenderFrames();
        }

        await Assert.That(waiting).IsNull();
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that rescheduling repeating wake-ups allocates nothing, from their own work, from outside and while waiting.</summary>
    [Test]
    public async Task Rescheduling_a_repeating_wake_up_allocates_nothing()
    {
        var time = new ManualTimeProvider();
        using var headless = Open(time: time);
        var clock = headless.Window.AnimationClock;
        var runs = new int[1];
        var wakeUps = new WakeUp[100];
        for (var i = 0; i < wakeUps.Length; i++)
        {
            wakeUps[i] = clock.Schedule(Milliseconds(i % 7 + 1), runs, static (runs, wakeUp) =>
            {
                runs[0]++;
                wakeUp.ScheduleAt(wakeUp.Due + Milliseconds(10));
            });
        }

        void Repeat(int times)
        {
            for (var i = 0; i < times; i++)
            {
                time.Advance(Milliseconds(1));
                headless.RenderFrames();
                wakeUps[i % wakeUps.Length].Schedule(Milliseconds(5));
                wakeUps[(i + 1) % wakeUps.Length].Cancel();
                wakeUps[(i + 1) % wakeUps.Length].Schedule(Milliseconds(3));
                clock.Pause();
                clock.Step(Milliseconds(1));
                headless.RenderFrames();
                clock.Resume();
            }
        }

        Repeat(200);
        var warm = runs[0];

        var before = GC.GetAllocatedBytesForCurrentThread();
        Repeat(1_000);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(runs[0]).IsGreaterThan(warm + 1_000);
        await Assert.That(allocated).IsEqualTo(0);
    }

    /// <summary>Checks that a repeating wake-up that redraws a Box allocates nothing on either thread once it has run.</summary>
    [Test]
    public async Task A_repeating_wake_up_that_redraws_allocates_nothing_on_either_thread()
    {
        var time = new ManualTimeProvider();
        using var headless = new HeadlessWindow(new FakeGpuBackend(), _size, time: time);
        var box = headless.Window.AddBox(new Rect(0f, 0f, 8f, 8f), Color.Black);
        headless.RenderFrames();
        headless.Window.AnimationClock.Schedule(Milliseconds(500), box, static (box, wakeUp) =>
        {
            box.Fill = box.Fill == Color.Black ? Color.White : Color.Black;
            wakeUp.ScheduleAt(wakeUp.Due + Milliseconds(500));
        });

        void Blink(int times)
        {
            for (var i = 0; i < times; i++)
            {
                time.Advance(Milliseconds(500));
                headless.RenderFrames();
            }
        }

        Blink(20);

        var before = GC.GetAllocatedBytesForCurrentThread();
        Blink(100);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var frames = new FrameRecord[100];
        headless.Timeline.CopyRecent(frames);

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(121);
        await Assert.That(allocated).IsEqualTo(0);
        await Assert.That(frames.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Helper: runs work and catches what it throws.</summary>
    /// <param name="work">The work.</param>
    /// <returns>The exception, or <see langword="null"/> when it threw none.</returns>
    private static Exception? Catch(Action work)
    {
        try
        {
            work();

            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Helper: gets a time of a number of milliseconds.</summary>
    /// <param name="milliseconds">The milliseconds.</param>
    /// <returns>The time.</returns>
    private static TimeSpan Milliseconds(int milliseconds) => TimeSpan.FromMilliseconds(milliseconds);

    /// <summary>Helper: opens a headless window and presents its first frame.</summary>
    /// <param name="gpu">The GPU backend, or <see langword="null"/> for a new recording backend.</param>
    /// <param name="time">The time source, or <see langword="null"/> for that of the system.</param>
    /// <returns>The window.</returns>
    private static HeadlessWindow Open(RecordingGpuBackend? gpu = null, TimeProvider? time = null)
    {
        var headless = new HeadlessWindow(gpu ?? new RecordingGpuBackend(), _size, time: time);
        headless.RenderFrames();

        return headless;
    }
}
