using Gooey;
using Gooey.Rendering;

/// <summary>Tests that an Element clips what it holds to its rectangle, rounded corners included, in the draw list and in the Damage.</summary>
public sealed class ClippingTests
{
    /// <summary>The color of the clipping Element.</summary>
    private static readonly Color _frame = new(0.5f, 0.5f, 0.5f);

    /// <summary>The color of what is clipped.</summary>
    private static readonly Color _content = new(1f, 0f, 0f);

    /// <summary>The color of what is clipped by a second Element.</summary>
    private static readonly Color _inner = new(0f, 1f, 0f);

    /// <summary>Checks that an Element that clips has its children drawn through a clip region of its rectangle.</summary>
    [Test]
    public async Task A_clipping_element_draws_its_children_through_its_rectangle()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame);
        frame.Overflow = Overflow.Clip;
        frame.AddBox(new Rect(-20f, 0f, 200f, 30f), _content);

        scene.RenderFrames();
        var quads = scene.Quads();

        await Assert.That(scene.Clips().Single()).IsEqualTo(new ClipRegion(new Rect(10f, 20f, 100f, 50f), 0f));
        await Assert.That(string.Join(' ', quads.Select(static quad => quad.Clip))).IsEqualTo("0 1");
    }

    /// <summary>Checks that Elements that do not clip leave the draw list unclipped, as before.</summary>
    [Test]
    public async Task Elements_that_do_not_clip_draw_with_no_clip_region()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame);
        frame.AddBox(new Rect(-20f, 0f, 200f, 30f), _content);

        scene.RenderFrames();

        await Assert.That(scene.Clips().Length).IsEqualTo(0);
        await Assert.That(scene.Quads().All(static quad => quad.Clip == 0)).IsTrue();
    }

    /// <summary>Checks that the clip follows the rounded corners of the Element that clips.</summary>
    [Test]
    public async Task A_clip_has_the_rounded_corners_of_its_element()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame, cornerRadius: 12f);
        frame.Overflow = Overflow.Clip;
        frame.AddBox(new Rect(0f, 0f, 30f, 30f), _content);

        scene.RenderFrames();

        await Assert.That(scene.Clips().Single()).IsEqualTo(new ClipRegion(new Rect(10f, 20f, 100f, 50f), 12f));
    }

    /// <summary>Checks that a group, which has no corners, clips to its rectangle with square corners.</summary>
    [Test]
    public async Task A_group_clips_with_square_corners()
    {
        using var scene = new OverflowScene();
        var group = scene.Window.AddGroup();
        group.Layout = new StackLayout();
        group.Position = new Point(5f, 6f);
        group.Overflow = Overflow.Clip;
        group.AddBox(new Rect(0f, 0f, 90f, 10f), _content);

        scene.RenderFrames();

        await Assert.That(scene.Clips().Single()).IsEqualTo(new ClipRegion(new Rect(5f, 6f, 90f, 10f), 0f));
    }

    /// <summary>Checks that an Element inside a clip that clips as well is drawn through the overlap of both.</summary>
    [Test]
    public async Task Nested_clips_draw_through_the_overlap_of_both()
    {
        using var scene = new OverflowScene();
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 100f, 100f), _frame);
        outer.Overflow = Overflow.Clip;
        var inner = outer.AddBox(new Rect(60f, 20f, 100f, 40f), _inner);
        inner.Overflow = Overflow.Clip;
        inner.AddBox(new Rect(-10f, 0f, 300f, 300f), _content);

        scene.RenderFrames();
        var content = scene.Quads().Single(static quad => quad.Color.Equals(_content));

        await Assert.That(scene.ClipOf(content)).IsEqualTo(new ClipRegion(new Rect(60f, 20f, 40f, 40f), 0f));
    }

    /// <summary>Checks that the Element that clips is not clipped by itself.</summary>
    [Test]
    public async Task An_element_is_not_clipped_by_its_own_rectangle()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame);
        frame.Overflow = Overflow.Clip;

        scene.RenderFrames();

        await Assert.That(scene.Quads().Single().Clip).IsEqualTo(0);
    }

    /// <summary>Checks that a fixed Element is not clipped by the Elements it is inside of, as in CSS.</summary>
    [Test]
    public async Task A_fixed_element_escapes_the_clip_of_its_ancestors()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame);
        frame.Overflow = Overflow.Clip;
        var banner = frame.AddBox(new Rect(0f, 0f, 300f, 10f), _content);
        banner.Positioning = Positioning.Fixed;
        banner.Offsets = new PositionOffsets(Start: 0f, Top: 0f);

        scene.RenderFrames();

        await Assert.That(scene.Quads().Single(static quad => quad.Color.Equals(_content)).Clip).IsEqualTo(0);
    }

    /// <summary>Checks that text is clipped as well.</summary>
    [Test]
    public async Task Text_is_drawn_through_the_clip_of_its_parent()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame);
        frame.Overflow = Overflow.Clip;
        frame.AddText(new Point(0f, 0f), "Hello", new Font("Latin", 16f), Color.Black);

        scene.RenderFrames();
        var runs = scene.Gpu.LastFrame.GlyphRuns.ToArray();

        await Assert.That(runs.Select(static run => run.Clip).Distinct().Single()).IsEqualTo(1);
    }

    /// <summary>Checks that changing what a clip holds damages only the part inside the clip.</summary>
    [Test]
    public async Task Damage_stays_inside_the_clip()
    {
        using var scene = new OverflowScene();
        var frame = scene.Window.AddBox(new Rect(10f, 20f, 100f, 50f), _frame);
        frame.Overflow = Overflow.Clip;
        var content = frame.AddBox(new Rect(-50f, -50f, 400f, 400f), _content);
        scene.RenderFrames();

        content.Fill = new Color(0f, 0f, 1f);
        scene.RenderFrames();
        var damage = scene.Gpu.LastFrame.Damage.ToArray();

        await Assert.That(damage.Single()).IsEqualTo(new PixelRect(9, 19, 102, 52));
    }
}
