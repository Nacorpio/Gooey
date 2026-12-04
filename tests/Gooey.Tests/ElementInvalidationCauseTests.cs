using Gooey;
using Gooey.Testing;

/// <summary>Tests that each Invalidation Cause names the Element it concerns and the reason.</summary>
/// <remarks>Another test can run on the same thread while one awaits, so these tests look only at the causes of their own window.</remarks>
public sealed class ElementInvalidationCauseTests
{
    /// <summary>Checks that adding, changing, reordering and removing an Element each record a cause that names it.</summary>
    [Test]
    public async Task Changes_to_an_element_record_causes_that_name_it()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200));
        using var log = InvalidationCauseLog.Start(4096);

        var box = headless.Window.AddBox(new Rect(1f, 1f, 4f, 4f), Color.Black);
        var text = headless.Window.AddText(new Point(8f, 8f), "a", new Font("Segoe UI", 12f), Color.Black);
        box.Fill = Color.White;
        text.Content = "b";
        text.Font = new Font("Segoe UI", 14f);
        box.MoveToFront();
        text.Remove();

        var causes = CausesOf(log, headless.Window);
        await Assert.That(string.Join(", ", causes.Select(static cause => cause.Reason))).IsEqualTo(
            "ElementAdded, ElementAdded, ElementChanged, ElementChanged, ElementChanged, ElementMoved, ElementRemoved");
        ElementId[] named = [box.Id, text.Id, box.Id, text.Id, text.Id, box.Id, text.Id];
        await Assert.That(causes.Select(static cause => cause.Element).SequenceEqual(named)).IsTrue();
        await Assert.That(causes.All(static cause => cause.SignalId == 0)).IsTrue();
    }

    /// <summary>Checks that setting a value an Element already has records no cause.</summary>
    [Test]
    public async Task An_equal_value_records_no_cause()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200));
        var box = headless.Window.AddBox(new Rect(1f, 1f, 4f, 4f), Color.Black);
        using var log = InvalidationCauseLog.Start(4096);

        box.Fill = Color.Black;

        await Assert.That(CausesOf(log, headless.Window)).IsEmpty();
    }

    /// <summary>Checks that a change of the window itself names the root of its Element tree.</summary>
    [Test]
    public async Task Changes_to_the_window_record_causes_that_name_its_root()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(320, 200));
        using var log = InvalidationCauseLog.Start(4096);

        headless.Window.Background = Color.Black;
        headless.Window.Resize(new PixelSize(100, 100));
        headless.Window.Invalidate();

        var causes = CausesOf(log, headless.Window);
        await Assert.That(string.Join(", ", causes.Select(static cause => cause.Reason)))
            .IsEqualTo("BackgroundChanged, WindowResized, Requested");
        await Assert.That(causes.All(static cause => cause.Element == ElementId.Root)).IsTrue();
    }

    /// <summary>Checks that a Signal write, which concerns no Element until something reads it, names no window.</summary>
    [Test]
    public async Task A_signal_write_names_no_element()
    {
        var signal = new Signal<int>(0);
        using var log = InvalidationCauseLog.Start(4096);

        signal.Value = 1;

        var cause = log.ToArray().Single(cause => cause.SignalId == signal.Id);
        await Assert.That(cause.WindowId).IsEqualTo(0);
        await Assert.That(cause.Element).IsEqualTo(ElementId.Root);
    }

    /// <summary>Helper: gets the causes that concern one window.</summary>
    /// <param name="log">The log.</param>
    /// <param name="window">The window.</param>
    /// <returns>The causes, oldest first.</returns>
    private static InvalidationCause[] CausesOf(InvalidationCauseLog log, Window window) =>
        [.. log.ToArray().Where(cause => cause.WindowId == window.Id)];
}
