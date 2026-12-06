using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that Direct3D 12 on the WARP software adapter clips what an Element holds, scrolls it, and holds sticky Elements in view, with the rounded corners antialiased and every frame allocating nothing.</summary>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class ClippingRenderingTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(64, 48);

    /// <summary>The color of what is clipped, whose channels convert to exact 8-bit values.</summary>
    private static readonly Color _red = new(1f, 0f, 0f);

    /// <summary>The color of what is clipped by a second Element.</summary>
    private static readonly Color _blue = new(0f, 0f, 1f);

    /// <summary>The color of the Element that clips, which shows only where nothing clipped covers it.</summary>
    private static readonly Color _gray = new(0.6f, 0.6f, 0.6f);

    /// <summary>The color of the second sticky header.</summary>
    private static readonly Color _yellow = new(1f, 1f, 0f);

    /// <summary>The gray of the Element that clips, as a captured pixel.</summary>
    private static readonly Rgba32 _grayPixel = new(153, 153, 153, 255);

    /// <summary>Yellow, as a captured pixel.</summary>
    private static readonly Rgba32 _yellowPixel = new(255, 255, 0, 255);

    /// <summary>Red, as a captured pixel.</summary>
    private static readonly Rgba32 _redPixel = new(255, 0, 0, 255);

    /// <summary>Blue, as a captured pixel.</summary>
    private static readonly Rgba32 _bluePixel = new(0, 0, 255, 255);

    /// <summary>The default background as a captured pixel.</summary>
    private static readonly Rgba32 _whitePixel = new(255, 255, 255, 255);

    /// <summary>Checks that a child that is larger than its parent is drawn only inside the parent.</summary>
    [Test]
    public async Task A_clip_cuts_off_what_a_child_draws_outside_it()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var frame = headless.Window.AddBox(new Rect(8f, 8f, 32f, 24f), _gray);
        frame.Overflow = Overflow.Clip;
        frame.AddBox(new Rect(-8f, -8f, 64f, 48f), _red);

        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That(image.GetPixel(8, 8)).IsEqualTo(_redPixel);
        await Assert.That(image.GetPixel(39, 31)).IsEqualTo(_redPixel);
        await Assert.That(image.GetPixel(7, 20)).IsEqualTo(_whitePixel);
        await Assert.That(image.GetPixel(40, 20)).IsEqualTo(_whitePixel);
        await Assert.That(image.GetPixel(20, 7)).IsEqualTo(_whitePixel);
        await Assert.That(image.GetPixel(20, 32)).IsEqualTo(_whitePixel);
    }

    /// <summary>Checks that the corners of the clip are rounded, and antialiased like the corners of a Box.</summary>
    [Test]
    public async Task A_clip_with_rounded_corners_rounds_what_it_holds()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var frame = headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _gray, 10f);
        frame.Overflow = Overflow.Clip;
        frame.AddBox(new Rect(0f, 0f, 48f, 32f), _red);

        headless.RenderFrames();
        var image = headless.Capture();

        await Assert.That(image.GetPixel(32, 24)).IsEqualTo(_redPixel);
        await Assert.That(image.GetPixel(30, 8)).IsEqualTo(_redPixel);
        await Assert.That(image.GetPixel(8, 8)).IsEqualTo(_whitePixel);
        await Assert.That(image.GetPixel(55, 39)).IsEqualTo(_whitePixel);
        await Assert.That(CountBlended(image, _redPixel, _whitePixel)).IsGreaterThan(0);
    }

    /// <summary>Checks that text, which a separate pipeline draws, is clipped as well.</summary>
    [Test]
    public async Task A_clip_cuts_off_text()
    {
        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(96, 48));
        var frame = headless.Window.AddBox(new Rect(0f, 0f, 24f, 48f), _gray);
        frame.Overflow = Overflow.Clip;
        frame.AddText(new Point(0f, 4f), "WWWWWWWWWWWW", new Font("Segoe UI", 20f), Color.Black);

        headless.RenderFrames();
        var image = headless.Capture();

        var inside = false;
        for (var y = 0; y < 48; y++)
        {
            for (var x = 0; x < 24; x++)
                inside |= image.GetPixel(x, y) != _grayPixel && image.GetPixel(x, y) != _whitePixel;
        }

        var outside = false;
        for (var y = 0; y < 48; y++)
        {
            for (var x = 24; x < 96; x++)
                outside |= image.GetPixel(x, y) != _whitePixel;
        }

        await Assert.That(inside).IsTrue();
        await Assert.That(outside).IsFalse();
    }

    /// <summary>Checks that scrolling shows other pixels through the same clip.</summary>
    [Test]
    public async Task Scrolling_moves_what_the_clip_shows()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var list = ScrollingList(headless);

        headless.RenderFrames();
        var before = headless.Capture();
        list.ScrollOffset = new Point(0f, 10f);
        headless.RenderFrames();
        var after = headless.Capture();

        // The red row is 20 pixels tall from y 8, so it ends at 28 before scrolling and at 18 after scrolling 10.
        await Assert.That((before.GetPixel(10, 12), before.GetPixel(10, 22), before.GetPixel(10, 30))).IsEqualTo((_redPixel, _redPixel, _bluePixel));
        await Assert.That((after.GetPixel(10, 12), after.GetPixel(10, 22), after.GetPixel(10, 7))).IsEqualTo((_redPixel, _bluePixel, _whitePixel));
    }

    /// <summary>Checks that a sticky header stays at the top of the clip while its section scrolls, and leaves with it.</summary>
    [Test]
    public async Task A_sticky_header_stays_in_view_while_its_section_scrolls()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var list = StickyList(headless);

        headless.RenderFrames();
        var start = headless.Capture();
        list.ScrollOffset = new Point(0f, 20f);
        headless.RenderFrames();
        var scrolled = headless.Capture();
        list.ScrollOffset = new Point(0f, 36f);
        headless.RenderFrames();
        var leaving = headless.Capture();

        // The headers are 8 pixels tall, in sections of 40, in a list that starts at y 4. At 36 the first section ends at y 8, and takes its header up to there.
        await Assert.That((start.GetPixel(10, 5), scrolled.GetPixel(10, 5), scrolled.GetPixel(10, 13))).IsEqualTo((_redPixel, _redPixel, _bluePixel));
        await Assert.That((leaving.GetPixel(10, 5), leaving.GetPixel(10, 10))).IsEqualTo((_redPixel, _yellowPixel));
    }

    /// <summary>Checks that rounded clipping matches its stored golden image.</summary>
    [Test]
    public void A_rounded_clip_matches_its_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var frame = headless.Window.AddBox(new Rect(8f, 8f, 48f, 32f), _gray, 10f);
        frame.Overflow = Overflow.Clip;
        frame.AddBox(new Rect(-4f, 4f, 40f, 40f), _red, 6f);
        var inner = frame.AddBox(new Rect(24f, -6f, 40f, 20f), _blue);
        inner.Overflow = Overflow.Clip;
        inner.AddBox(new Rect(-10f, 0f, 80f, 10f), new Color(0f, 0.6f, 0f));

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "clip-rounded.png"));
    }

    /// <summary>Checks that a scrolled list with a sticky header matches its stored golden image.</summary>
    [Test]
    public void A_scrolled_list_with_a_sticky_header_matches_its_golden_image()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var list = StickyList(headless);
        list.ScrollOffset = new Point(0f, 24f);

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "scroll-sticky.png"));
    }

    /// <summary>Checks that frames that scroll allocate nothing once everything exists: on the UI thread from the first frame, on the render thread once its GPU objects are warm.</summary>
    [Test]
    public async Task Scrolled_frames_allocate_nothing()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        var list = StickyList(headless);
        list.AddText(new Point(2f, 2f), "Scroll", new Font("Segoe UI", 10f), Color.Black);

        for (var i = 0; i < 12; i++)
        {
            list.ScrollOffset = new Point(0f, i * 3f);
            headless.RenderFrames();
        }

        var frames = new FrameRecord[16];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.AsSpan(6, count - 6).ToArray();

        await Assert.That(count).IsEqualTo(12);
        await Assert.That(frames.AsSpan(0, count).ToArray().Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Adds a scrolling Box of 32 by 24 pixels at (8, 8) with a red row of 20 pixels and a blue one below it.</summary>
    /// <param name="headless">The window.</param>
    /// <returns>The scrolling Box.</returns>
    private static Box ScrollingList(HeadlessWindow headless)
    {
        var list = headless.Window.AddBox(new Rect(8f, 8f, 32f, 24f), _gray);
        list.Overflow = Overflow.Scroll;
        list.AddBox(new Rect(0f, 0f, 32f, 20f), _red);
        list.AddBox(new Rect(0f, 20f, 32f, 20f), _blue);

        return list;
    }

    /// <summary>Adds a scrolling Box of 40 by 40 pixels at (4, 4) with two sections of 40 pixels, each with a red sticky header of 8 pixels at its top.</summary>
    /// <param name="headless">The window.</param>
    /// <returns>The scrolling Box.</returns>
    private static Box StickyList(HeadlessWindow headless)
    {
        var list = headless.Window.AddBox(new Rect(4f, 4f, 40f, 40f), _gray);
        list.Overflow = Overflow.Scroll;
        list.Layout = new StackLayout();
        for (var i = 0; i < 2; i++)
        {
            var section = list.AddBox(new Rect(0f, 0f, 0f, 40f), i == 0 ? _blue : new Color(0f, 0.6f, 0f));
            var header = section.AddBox(new Rect(0f, 0f, 40f, 8f), i == 0 ? _red : _yellow);
            header.Positioning = Positioning.Sticky;
            header.Offsets = new PositionOffsets(Top: 0f);
        }

        return list;
    }

    /// <summary>Counts the pixels that are neither of two colors, which an antialiased edge between them has.</summary>
    /// <param name="image">The image.</param>
    /// <param name="first">The first color.</param>
    /// <param name="second">The second color.</param>
    /// <returns>The number of pixels with another color.</returns>
    private static int CountBlended(FrameImage image, Rgba32 first, Rgba32 second)
    {
        var count = 0;
        for (var y = 0; y < image.Size.Height; y++)
        {
            for (var x = 0; x < image.Size.Width; x++)
            {
                var pixel = image.GetPixel(x, y);
                if (pixel != first && pixel != second)
                    count++;
            }
        }

        return count;
    }
}
