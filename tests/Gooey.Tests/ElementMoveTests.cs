using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Elements move among their siblings, and that a Group holds Elements without drawing anything.</summary>
public sealed class ElementMoveTests
{
    /// <summary>Checks that a Group draws nothing itself and draws its children where it stands among its siblings.</summary>
    [Test]
    public async Task A_group_draws_only_its_children_at_its_place_among_its_siblings()
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));

        headless.Window.AddBox(At(1f), Color.Black);
        var group = headless.Window.AddGroup();
        headless.Window.AddBox(At(4f), Color.Black);
        group.AddBox(At(2f), Color.Black);
        group.AddGroup().AddBox(At(3f), Color.Black);
        headless.RenderFrames();
        var shown = Positions(gpu.LastFrame);
        group.Remove();
        headless.RenderFrames();

        await Assert.That(shown).IsEqualTo("1,2,3,4");
        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo("1,4");
    }

    /// <summary>Checks that adding an empty Group presents no frame.</summary>
    [Test]
    public async Task Adding_a_group_presents_no_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        headless.RenderFrames();

        headless.Window.AddGroup();
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that moving an Element before a sibling takes its subtree along and presents a frame.</summary>
    /// <param name="moved">The index of the moved child.</param>
    /// <param name="before">The index of the sibling it moves before.</param>
    /// <param name="expected">The positions after the move, with the child of the first Box after it.</param>
    [Test]
    [Arguments(0, 2, "2,1,10,3")]
    [Arguments(2, 0, "3,1,10,2")]
    [Arguments(1, 0, "2,1,10,3")]
    [Arguments(2, 1, "1,10,3,2")]
    public async Task Moving_an_element_before_a_sibling_takes_its_subtree_along(int moved, int before, string expected)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        var parent = headless.Window.AddGroup();
        Box[] children = [parent.AddBox(At(1f), Color.Black), parent.AddBox(At(2f), Color.Black), parent.AddBox(At(3f), Color.Black)];
        children[0].AddBox(At(10f), Color.Black);
        headless.RenderFrames();

        ((Element)children[moved]).MoveBefore(children[before]);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo(expected);
        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(2);
    }

    /// <summary>Checks that moving an Element to the end makes it the last child, and that siblings added later follow it.</summary>
    /// <param name="moved">The index of the moved child.</param>
    /// <param name="expected">The positions after the move and one more addition.</param>
    [Test]
    [Arguments(0, "2,3,1,9")]
    [Arguments(1, "1,3,2,9")]
    public async Task Moving_an_element_to_the_end_makes_it_the_last_child(int moved, string expected)
    {
        var gpu = new RecordingGpuBackend();
        using var headless = new HeadlessWindow(gpu, new PixelSize(64, 48));
        Element[] children = [headless.Window.AddBox(At(1f), Color.Black), headless.Window.AddBox(At(2f), Color.Black), headless.Window.AddBox(At(3f), Color.Black)];

        children[moved].MoveToEnd();
        headless.Window.AddBox(At(9f), Color.Black);
        headless.RenderFrames();

        await Assert.That(Positions(gpu.LastFrame)).IsEqualTo(expected);
    }

    /// <summary>Checks that a move that leaves an Element where it is presents no frame.</summary>
    [Test]
    public async Task A_move_to_the_place_an_element_already_has_presents_no_frame()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        Element first = headless.Window.AddBox(At(1f), Color.Black);
        Element last = headless.Window.AddBox(At(2f), Color.Black);
        headless.RenderFrames();

        first.MoveBefore(last);
        first.MoveBefore(first);
        last.MoveToEnd();
        headless.RenderFrames();

        await Assert.That(headless.Timeline.FramesPresented).IsEqualTo(1);
    }

    /// <summary>Checks that an Element moves only among its siblings, and only while both are in the tree.</summary>
    [Test]
    public async Task An_element_moves_only_before_a_sibling_that_is_in_the_tree()
    {
        using var headless = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        Element element = headless.Window.AddBox(At(1f), Color.Black);
        Element child = ((Box)headless.Window.AddBox(At(2f), Color.Black)).AddBox(At(3f), Color.Black);
        Element removed = headless.Window.AddBox(At(4f), Color.Black);
        removed.Remove();

        await Assert.That(() => element.MoveBefore(child)).Throws<ArgumentException>();
        await Assert.That(() => element.MoveBefore(removed)).Throws<InvalidOperationException>();
        await Assert.That(() => removed.MoveBefore(element)).Throws<InvalidOperationException>();
        await Assert.That(() => removed.MoveToEnd()).Throws<InvalidOperationException>();
        await Assert.That(removed.IsRemoved).IsTrue();
        await Assert.That(element.IsRemoved).IsFalse();
    }

    /// <summary>Checks that an Element of one window does not move before an Element of another.</summary>
    [Test]
    public async Task An_element_does_not_move_before_an_element_of_another_window()
    {
        using var first = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        using var second = new HeadlessWindow(new RecordingGpuBackend(), new PixelSize(64, 48));
        Element element = first.Window.AddBox(At(1f), Color.Black);
        Element other = second.Window.AddBox(At(1f), Color.Black);

        await Assert.That(() => element.MoveBefore(other)).Throws<ArgumentException>();
    }

    /// <summary>Helper: gets a one-pixel rectangle that a test recognizes by its horizontal position.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <returns>The rectangle.</returns>
    private static Rect At(float x) => new(x, 0f, 1f, 1f);

    /// <summary>Helper: lists the horizontal positions of a frame's quads, in draw order.</summary>
    /// <param name="frame">The frame.</param>
    /// <returns>The positions, separated by commas.</returns>
    private static string Positions(FramePacket frame) => string.Join(',', frame.Quads.ToArray().Select(static quad => quad.Bounds.X));
}
