using Gooey;
using Gooey.Input;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that a Behavior recognizes click, double click, long press and drag from pointer reports, with thresholds from the platform and time from a manual source.</summary>
public sealed class GestureTests
{
    /// <summary>A point inside the Element under test.</summary>
    private static readonly Point _inside = new(10f, 10f);

    /// <summary>A point inside the Element, a little past the drag threshold from <see cref="_inside"/>.</summary>
    private static readonly Point _nearby = new(20f, 10f);

    /// <summary>A point that is not over the Element.</summary>
    private static readonly Point _outside = new(60f, 45f);

    /// <summary>Checks that a press and release without movement is one click.</summary>
    [Test]
    public async Task Pressing_and_releasing_in_place_is_a_click()
    {
        using var scene = Open(out _, out var log, out _);

        Click(scene, _inside);

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1");
    }

    /// <summary>Checks that a small movement between press and release is still a click.</summary>
    [Test]
    public async Task Moving_less_than_the_drag_threshold_is_still_a_click()
    {
        using var scene = Open(out _, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, new Point(12f, 11f));
        scene.SendPointer(PointerEventKind.Release, new Point(12f, 11f));

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1");
    }

    /// <summary>Checks that two clicks within the double click time and distance make a double click.</summary>
    [Test]
    public async Task Two_clicks_within_the_time_and_distance_are_a_double_click()
    {
        using var scene = Open(out var time, out var log, out _);

        Click(scene, _inside);
        time.Advance(TimeSpan.FromMilliseconds(200));
        Click(scene, new Point(11f, 11f));

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1,click 2,double 2");
    }

    /// <summary>Checks that a second click after the double click time is a single click again.</summary>
    [Test]
    public async Task A_second_click_after_the_double_click_time_is_a_single_click()
    {
        using var scene = Open(out var time, out var log, out _);

        Click(scene, _inside);
        time.Advance(TimeSpan.FromMilliseconds(600));
        Click(scene, _inside);

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1,click 1");
    }

    /// <summary>Checks that a second click farther than the double click distance is a single click again.</summary>
    [Test]
    public async Task A_second_click_beyond_the_double_click_distance_is_a_single_click()
    {
        using var scene = Open(out var time, out var log, out _);

        Click(scene, _inside);
        time.Advance(TimeSpan.FromMilliseconds(100));
        Click(scene, _nearby);

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1,click 1");
    }

    /// <summary>Checks that the click after a double click starts a new series.</summary>
    [Test]
    public async Task The_click_after_a_double_click_starts_a_new_series()
    {
        using var scene = Open(out var time, out var log, out _);

        Click(scene, _inside);
        Click(scene, _inside);
        time.Advance(TimeSpan.FromMilliseconds(100));
        Click(scene, _inside);

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1,click 2,double 2,click 1");
    }

    /// <summary>Checks the start, moves and end of a drag, and that no click follows.</summary>
    [Test]
    public async Task Moving_past_the_drag_threshold_starts_a_drag_that_ends_on_release()
    {
        using var scene = Open(out _, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.SendPointer(PointerEventKind.Move, new Point(25f, 12f));
        scene.SendPointer(PointerEventKind.Release, new Point(25f, 12f));

        await Assert.That(string.Join(",", log)).IsEqualTo("drag-start 10,0,drag-move 5,2,drag-end 0,0");
    }

    /// <summary>Checks that a drag goes on while the pointer is outside its Element, because the Element holds the pointer.</summary>
    [Test]
    public async Task A_drag_continues_outside_the_element()
    {
        using var scene = Open(out _, out var log, out var gestures);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.SendPointer(PointerEventKind.Move, _outside);
        var dragging = gestures.IsDragging;
        scene.SendPointer(PointerEventKind.Release, _outside);

        await Assert.That(dragging).IsTrue();
        await Assert.That(gestures.IsActive).IsFalse();
        await Assert.That(log.Count(static entry => entry.StartsWith("drag-move", StringComparison.Ordinal))).IsEqualTo(1);
        await Assert.That(log[^1]).IsEqualTo("drag-end 0,0");
    }

    /// <summary>Checks that pressing Escape cancels a drag, and that releasing afterwards reports nothing.</summary>
    [Test]
    public async Task Pressing_escape_cancels_a_drag()
    {
        using var scene = Open(out _, out var log, out var gestures);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.SendKey(Key.Escape);
        scene.SendPointer(PointerEventKind.Release, _nearby);

        await Assert.That(string.Join(",", log)).IsEqualTo("drag-start 10,0,drag-cancel 0,0");
        await Assert.That(gestures.IsActive).IsFalse();
    }

    /// <summary>Checks that taking the pointer away, as when the window is deactivated, cancels a drag.</summary>
    [Test]
    public async Task Losing_the_pointer_cancels_a_drag()
    {
        using var scene = Open(out _, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.Window.CancelPointerCapture();

        await Assert.That(string.Join(",", log)).IsEqualTo("drag-start 10,0,drag-cancel 0,0");
    }

    /// <summary>Checks that the Cancel report bubbles from the Element that holds the pointer to its ancestors, so a drag an ancestor follows ends too.</summary>
    [Test]
    public async Task Cancelling_the_pointer_bubbles_to_the_ancestors_of_the_holder()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), time: new ManualTimeProvider());
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 60f, 60f), Color.White);
        var child = parent.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        child.AddBehavior(new GestureBehavior());
        var seen = new List<PointerEventKind>();
        parent.AddBehavior(new RecordsPointer(seen));
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.Window.CancelPointerCapture();

        await Assert.That(seen).Contains(PointerEventKind.Cancel);
        await Assert.That(scene.Window.CapturedElement).IsNull();
    }

    /// <summary>Checks that an ancestor with its own gestures ends a drag it follows when a descendant holds the pointer and the pointer is lost.</summary>
    [Test]
    public async Task A_cancel_ends_the_drag_an_ancestor_follows_while_a_descendant_holds_the_pointer()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), time: new ManualTimeProvider());
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 60f, 60f), Color.White);
        var child = parent.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        child.AddBehavior(new GestureBehavior());
        var gestures = parent.AddBehavior(new GestureBehavior());
        var log = new List<string>();
        gestures.DragStarted += (in GestureInput _) => log.Add("drag-start");
        gestures.DragCanceled += (in GestureInput _) => log.Add("drag-cancel");
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.Window.CancelPointerCapture();

        await Assert.That(string.Join(",", log)).IsEqualTo("drag-start,drag-cancel");
    }

    /// <summary>Checks that a press cancelled before it moved reports nothing and does not make a click.</summary>
    [Test]
    public async Task A_cancelled_press_is_not_a_click()
    {
        using var scene = Open(out _, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.Window.CancelPointerCapture();
        scene.SendPointer(PointerEventKind.Release, _inside);

        await Assert.That(log).IsEmpty();
    }

    /// <summary>Checks that the secondary button makes a secondary click and no click.</summary>
    [Test]
    public async Task The_secondary_button_makes_a_secondary_click()
    {
        using var scene = Open(out _, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside, PointerButtons.Secondary);
        scene.SendPointer(PointerEventKind.Release, _inside, PointerButtons.Secondary);

        await Assert.That(string.Join(",", log)).IsEqualTo("secondary");
    }

    /// <summary>Checks that a touch held still makes a secondary click when the long press time is up, and no click on release.</summary>
    [Test]
    public async Task A_touch_held_still_is_a_long_press_that_is_a_secondary_click()
    {
        using var scene = Open(out var time, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside, device: PointerDevice.Touch, pointerId: 1);
        time.Advance(TimeSpan.FromMilliseconds(499));
        scene.RenderFrames();
        var early = log.Count;
        time.Advance(TimeSpan.FromMilliseconds(1));
        scene.RenderFrames();
        scene.SendPointer(PointerEventKind.Release, _inside, device: PointerDevice.Touch, pointerId: 1);

        await Assert.That(early).IsEqualTo(0);
        await Assert.That(string.Join(",", log)).IsEqualTo("secondary");
    }

    /// <summary>Checks that a touch released before the long press time is a click, and the long press does not fire later.</summary>
    [Test]
    public async Task A_touch_released_before_the_long_press_time_is_a_click()
    {
        using var scene = Open(out var time, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside, device: PointerDevice.Touch, pointerId: 1);
        time.Advance(TimeSpan.FromMilliseconds(200));
        scene.SendPointer(PointerEventKind.Release, _inside, device: PointerDevice.Touch, pointerId: 1);
        time.Advance(TimeSpan.FromMilliseconds(600));
        scene.RenderFrames();

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1");
    }

    /// <summary>Checks that a touch that moves past the threshold drags and makes no long press.</summary>
    [Test]
    public async Task A_touch_drags_like_a_mouse_and_makes_no_long_press()
    {
        using var scene = Open(out var time, out var log, out _);

        scene.SendPointer(PointerEventKind.Press, _inside, device: PointerDevice.Touch, pointerId: 1);
        scene.SendPointer(PointerEventKind.Move, _nearby, device: PointerDevice.Touch, pointerId: 1);
        time.Advance(TimeSpan.FromMilliseconds(600));
        scene.RenderFrames();
        scene.SendPointer(PointerEventKind.Release, _nearby, device: PointerDevice.Touch, pointerId: 1);

        await Assert.That(string.Join(",", log)).IsEqualTo("drag-start 10,0,drag-end 0,0");
    }

    /// <summary>Checks that an app replaces the platform's thresholds by providing settings in the Environment.</summary>
    [Test]
    public async Task An_app_sets_the_thresholds_in_the_environment()
    {
        var environment = EnvironmentValues.Empty.With<IGestureSettings>(new GestureSettings { DragThreshold = 30f });
        using var scene = Open(out _, out var log, out _, environment);

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.SendPointer(PointerEventKind.Release, _nearby);

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1");
    }

    /// <summary>Checks that the Settings property of the Behavior wins over the Environment.</summary>
    [Test]
    public async Task The_settings_of_a_behavior_win_over_the_environment()
    {
        using var scene = Open(out _, out var log, out var gestures);
        gestures.Settings = new GestureSettings { DragThreshold = 30f };

        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.SendPointer(PointerEventKind.Release, _nearby);

        await Assert.That(string.Join(",", log)).IsEqualTo("click 1");
    }

    /// <summary>Checks that the cursor follows the Element the mouse is over, the innermost Element with a cursor winning.</summary>
    [Test]
    public async Task The_cursor_changes_with_the_element_under_the_mouse()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        var child = parent.AddBox(new Rect(20f, 20f, 10f, 10f), Color.White);
        parent.Cursor = CursorShape.Hand;
        child.Cursor = CursorShape.Text;
        scene.RenderFrames();

        var initial = scene.Cursor;
        scene.SendPointer(PointerEventKind.Move, new Point(5f, 5f));
        var overParent = scene.Cursor;
        scene.SendPointer(PointerEventKind.Move, new Point(25f, 25f));
        var overChild = scene.Cursor;
        scene.SendPointer(PointerEventKind.Move, new Point(60f, 45f));
        var overNothing = scene.Cursor;

        await Assert.That(initial).IsEqualTo(CursorShape.Arrow);
        await Assert.That(overParent).IsEqualTo(CursorShape.Hand);
        await Assert.That(overChild).IsEqualTo(CursorShape.Text);
        await Assert.That(overNothing).IsEqualTo(CursorShape.Arrow);
        await Assert.That(child.Cursor).IsEqualTo(CursorShape.Text);
    }

    /// <summary>Checks that an Element with no cursor of its own shows the cursor of its ancestor.</summary>
    [Test]
    public async Task An_element_with_no_cursor_shows_the_cursor_of_its_ancestor()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var parent = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        parent.AddBox(new Rect(20f, 20f, 10f, 10f), Color.White);
        parent.Cursor = CursorShape.ResizeHorizontal;
        scene.RenderFrames();

        scene.SendPointer(PointerEventKind.Move, new Point(25f, 25f));

        await Assert.That(scene.Cursor).IsEqualTo(CursorShape.ResizeHorizontal);
    }

    /// <summary>Checks that recognizing clicks and drags allocates nothing once the Behavior has run.</summary>
    [Test]
    public async Task Recognizing_gestures_allocates_nothing()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend(), time: new ManualTimeProvider());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        var gestures = box.AddBehavior(new GestureBehavior());
        var count = 0;
        gestures.Clicked += (in GestureInput _) => count++;
        gestures.DragMoved += (in GestureInput _) => count++;
        scene.RenderFrames();
        AllocationWarmUp.Run(_ => Round(scene));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 100; i++)
            Round(scene);

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(count).IsGreaterThan(200);
    }

    /// <summary>Sends one click and one drag of three moves.</summary>
    /// <param name="scene">The scene.</param>
    private static void Round(FakeFontScene scene)
    {
        Click(scene, _inside);
        scene.SendPointer(PointerEventKind.Press, _inside);
        scene.SendPointer(PointerEventKind.Move, _nearby);
        scene.SendPointer(PointerEventKind.Move, new Point(25f, 12f));
        scene.SendPointer(PointerEventKind.Move, new Point(26f, 12f));
        scene.SendPointer(PointerEventKind.Release, new Point(26f, 12f));
    }

    /// <summary>Sends a press and a release at a point.</summary>
    /// <param name="scene">The scene.</param>
    /// <param name="position">The point.</param>
    private static void Click(FakeFontScene scene, Point position)
    {
        scene.SendPointer(PointerEventKind.Press, position);
        scene.SendPointer(PointerEventKind.Release, position);
    }

    /// <summary>Opens a window with an Element of 40 by 40 pixels that has a Behavior, which writes each gesture to a log.</summary>
    /// <param name="time">The time source of the platform.</param>
    /// <param name="log">The gestures, as text.</param>
    /// <param name="gestures">The Behavior.</param>
    /// <param name="environment">The values the app provides to the window, or <see langword="null"/> for none.</param>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open(out ManualTimeProvider time, out List<string> log, out GestureBehavior gestures, EnvironmentValues? environment = null)
    {
        time = new ManualTimeProvider();
        var scene = new FakeFontScene(new RecordingGpuBackend(), environment, time: time);
        var box = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        var entries = log = [];
        gestures = box.AddBehavior(new GestureBehavior());
        gestures.Clicked += (in GestureInput gesture) => entries.Add($"click {gesture.ClickCount}");
        gestures.DoubleClicked += (in GestureInput gesture) => entries.Add($"double {gesture.ClickCount}");
        gestures.SecondaryClicked += (in GestureInput _) => entries.Add("secondary");
        gestures.DragStarted += (in GestureInput gesture) => entries.Add($"drag-start {gesture.Delta.X},{gesture.Delta.Y}");
        gestures.DragMoved += (in GestureInput gesture) => entries.Add($"drag-move {gesture.Delta.X},{gesture.Delta.Y}");
        gestures.DragEnded += (in GestureInput gesture) => entries.Add($"drag-end {gesture.Delta.X},{gesture.Delta.Y}");
        gestures.DragCanceled += (in GestureInput gesture) => entries.Add($"drag-cancel {gesture.Delta.X},{gesture.Delta.Y}");
        scene.RenderFrames();

        return scene;
    }

    /// <summary>A Behavior that records the kind of each pointer report that reaches its Element.</summary>
    /// <param name="seen">Where the kinds are written.</param>
    private sealed class RecordsPointer(List<PointerEventKind> seen) : PointerBehavior
    {
        /// <inheritdoc/>
        protected override void OnPointer(in PointerInput pointer, ref InputContext context) => seen.Add(pointer.Kind);
    }
}
