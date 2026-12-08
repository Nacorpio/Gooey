using Gooey;
using Gooey.Input;
using Gooey.Testing;

/// <summary>Tests that pointer Input Events reach the window and find the topmost Element under them, as the last frame drew it.</summary>
public sealed class HitTestTests
{
    /// <summary>Checks that of two overlapping siblings the one drawn later is hit in the overlap, and each is hit alone elsewhere.</summary>
    [Test]
    public async Task The_sibling_drawn_last_is_hit_where_two_overlap()
    {
        using var scene = Open();
        var first = scene.Window.AddBox(new Rect(0f, 0f, 30f, 30f), Color.Black);
        var second = scene.Window.AddBox(new Rect(20f, 20f, 30f, 30f), Color.White);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(25f, 25f))?.Id).IsEqualTo(second.Id);
        await Assert.That(scene.Window.HitTest(new Point(5f, 5f))?.Id).IsEqualTo(first.Id);
        await Assert.That(scene.Window.HitTest(new Point(45f, 45f))?.Id).IsEqualTo(second.Id);
        await Assert.That(scene.Window.HitTest(new Point(60f, 5f))).IsNull();
    }

    /// <summary>Checks that a child is hit above its parent, and the parent around it.</summary>
    [Test]
    public async Task A_child_is_hit_above_its_parent()
    {
        using var scene = Open();
        var parent = scene.Window.AddBox(new Rect(10f, 10f, 40f, 30f), Color.Black);
        var child = parent.AddBox(new Rect(5f, 5f, 10f, 10f), Color.White);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(17f, 17f))?.Id).IsEqualTo(child.Id);
        await Assert.That(scene.Window.HitTest(new Point(40f, 35f))?.Id).IsEqualTo(parent.Id);
    }

    /// <summary>Checks that stacking order decides: an Element with a z-index is hit above a later sibling without one.</summary>
    [Test]
    public async Task A_higher_z_index_is_hit_above_a_later_sibling()
    {
        using var scene = Open();
        var raised = scene.Window.AddBox(new Rect(0f, 0f, 30f, 30f), Color.Black);
        raised.Positioning = Positioning.Relative;
        raised.ZIndex = 5;
        _ = scene.Window.AddBox(new Rect(10f, 10f, 30f, 30f), Color.White);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(15f, 15f))?.Id).IsEqualTo(raised.Id);
    }

    /// <summary>Checks that an Element that is not hit-testable lets input through, and that its children are still hit.</summary>
    [Test]
    public async Task An_element_that_is_not_hit_testable_lets_input_through()
    {
        using var scene = Open();
        var below = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black);
        var glass = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), new Color(1f, 1f, 1f, 0.2f));
        var inside = glass.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White);
        glass.IsHitTestable = false;
        scene.RenderFrames();

        await Assert.That(glass.IsHitTestable).IsFalse();
        await Assert.That(scene.Window.HitTest(new Point(30f, 30f))?.Id).IsEqualTo(below.Id);
        await Assert.That(scene.Window.HitTest(new Point(5f, 5f))?.Id).IsEqualTo(inside.Id);
    }

    /// <summary>Checks that a transparent Element that takes input is hit.</summary>
    [Test]
    public async Task A_transparent_element_is_hit()
    {
        using var scene = Open();
        var clear = scene.Window.AddBox(new Rect(0f, 0f, 20f, 20f), new Color(0f, 0f, 0f, 0f));
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(10f, 10f))?.Id).IsEqualTo(clear.Id);
    }

    /// <summary>Checks that the corner outside a rounded Box is not a hit, and that the middle and the edges are.</summary>
    [Test]
    public async Task The_corner_outside_a_rounded_box_is_not_a_hit()
    {
        using var scene = Open();
        var pill = scene.Window.AddBox(new Rect(0f, 0f, 40f, 40f), Color.Black, 20f);
        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(1f, 1f))).IsNull();
        await Assert.That(scene.Window.HitTest(new Point(20f, 20f))?.Id).IsEqualTo(pill.Id);
        await Assert.That(scene.Window.HitTest(new Point(20f, 0.5f))?.Id).IsEqualTo(pill.Id);
        await Assert.That(scene.Window.HitTest(new Point(39.5f, 20f))?.Id).IsEqualTo(pill.Id);
    }

    /// <summary>Checks that an Element that was removed is not hit before the next frame, and that an Element that took its place is.</summary>
    [Test]
    public async Task A_removed_element_is_not_hit()
    {
        using var scene = Open();
        var gone = scene.Window.AddBox(new Rect(0f, 0f, 20f, 20f), Color.Black);
        scene.RenderFrames();
        gone.Remove();
        var replacement = scene.Window.AddBox(new Rect(0f, 0f, 10f, 10f), Color.White);

        await Assert.That(scene.Window.HitTest(new Point(5f, 5f))).IsNull();

        scene.RenderFrames();

        await Assert.That(scene.Window.HitTest(new Point(5f, 5f))?.Id).IsEqualTo(replacement.Id);
        await Assert.That(scene.Window.HitTest(new Point(15f, 15f))).IsNull();
    }

    /// <summary>Checks that a pointer Input Event from the platform sets the Element under the pointer, and that leaving clears it.</summary>
    [Test]
    public async Task A_pointer_event_sets_the_element_under_the_pointer()
    {
        using var scene = Open();
        var box = scene.Window.AddBox(new Rect(0f, 0f, 20f, 20f), Color.Black);
        scene.RenderFrames();

        scene.Send(new InputEvent(new PointerInput(PointerEventKind.Move, new Point(5f, 5f))));
        var over = scene.Window.PointerTarget?.Id;
        scene.Send(new InputEvent(new PointerInput(PointerEventKind.Move, new Point(40f, 5f))));
        var away = scene.Window.PointerTarget;
        scene.Send(new InputEvent(new PointerInput(PointerEventKind.Move, new Point(5f, 5f))));
        scene.Send(new InputEvent(new PointerInput(PointerEventKind.Leave, new Point(5f, 5f))));

        await Assert.That(over).IsEqualTo(box.Id);
        await Assert.That(away).IsNull();
        await Assert.That(scene.Window.PointerTarget).IsNull();
    }

    /// <summary>Checks that the headless window sends pointer reports of every device to the window.</summary>
    [Test]
    public async Task The_headless_window_sends_pointer_reports_for_every_device()
    {
        using var headless = Open();
        var box = headless.Window.AddBox(new Rect(0f, 0f, 20f, 20f), Color.Black);
        headless.RenderFrames();

        headless.SendPointer(PointerEventKind.Press, new Point(5f, 5f), PointerButtons.Primary, PointerDevice.Touch, pointerId: 3);
        var touched = headless.Window.PointerTarget?.Id;
        headless.SendPointer(PointerEventKind.Release, new Point(5f, 5f), PointerButtons.Primary, PointerDevice.Touch, pointerId: 3);
        headless.SendPointer(PointerEventKind.Move, new Point(50f, 40f), device: PointerDevice.Pen);
        var penAway = headless.Window.PointerTarget;
        headless.SendPointer(PointerEventKind.Cancel, new Point(5f, 5f));

        await Assert.That(touched).IsEqualTo(box.Id);
        await Assert.That(penAway).IsNull();
        await Assert.That(headless.Window.PointerTarget).IsNull();
    }

    /// <summary>Checks that an Input Event holds a pointer report without boxing, and that a default one holds nothing.</summary>
    [Test]
    public async Task An_input_event_holds_a_pointer_report_without_allocating()
    {
        var report = new PointerInput(PointerEventKind.Press, new Point(3f, 4f), PointerDevice.Touch, 2, PointerButtons.Primary, PointerButtons.Primary, Gooey.Commands.KeyModifiers.Ctrl, 99);
        var sink = 0f;
        for (var i = 0; i < 100; i++)
            sink += Read(new InputEvent(report));

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 10_000; i++)
            sink += Read(new InputEvent(report));
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
        await Assert.That(sink).IsGreaterThan(0f);
        await Assert.That(default(InputEvent).HasValue).IsFalse();
        await Assert.That(default(InputEvent).Value).IsNull();
        await Assert.That(new InputEvent(report).TryGetValue(out PointerInput read)).IsTrue();
        await Assert.That(read).IsEqualTo(report);
    }

    /// <summary>Checks that hit testing a dense window and routing pointer reports allocate nothing.</summary>
    [Test]
    [NotInParallel]
    public async Task Hit_testing_a_dense_window_allocates_nothing()
    {
        using var scene = Open();
        var root = scene.Window.AddBox(new Rect(0f, 0f, 64f, 48f), Color.Black);
        for (var i = 0; i < 5000; i++)
            root.AddBox(new Rect(i % 60, i / 100, 4f, 4f), Color.White);
        scene.RenderFrames();
        var move = new InputEvent(new PointerInput(PointerEventKind.Move, new Point(30f, 20f)));
        for (var i = 0; i < 50; i++)
        {
            _ = scene.Window.HitTest(new Point(30f, 20f));
            scene.Send(move);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 200; i++)
        {
            _ = scene.Window.HitTest(new Point(i % 64, 20f));
            scene.Send(move);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
    }

    /// <summary>Helper: reads a pointer report out of an Input Event.</summary>
    /// <param name="input">The Input Event.</param>
    /// <returns>The x position, or <c>0</c>.</returns>
    private static float Read(InputEvent input) => input.TryGetValue(out PointerInput pointer) ? pointer.Position.X : 0f;

    /// <summary>Helper: opens a window.</summary>
    /// <returns>The scene.</returns>
    private static FakeFontScene Open() => new(new RecordingGpuBackend());
}
