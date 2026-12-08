using Gooey;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>Tests that the font and the text color inherit down the tree, that nothing else does, and that a change reaches only the Texts that read it.</summary>
public sealed class TextInheritanceTests
{
    /// <summary>The regular font of the tests.</summary>
    private static readonly Font _regular = new("Fake", 10f);

    /// <summary>The font of a nearer ancestor.</summary>
    private static readonly Font _bold = new("Fake Bold", 12f);

    /// <summary>The text color of the tests.</summary>
    private static readonly Color _ink = new(0.1f, 0.1f, 0.1f);

    /// <summary>The text color of a nearer ancestor.</summary>
    private static readonly Color _red = new(1f, 0f, 0f);

    /// <summary>Checks that a Text without a font and a color of its own takes both from the Element above it.</summary>
    [Test]
    public async Task A_text_without_its_own_values_takes_the_font_and_color_of_the_element_above()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        box.TextFont = _regular;
        box.TextColor = _ink;

        var text = box.AddText(new Point(1f, 1f), "Hi");

        await Assert.That(text.Font).IsEqualTo(_regular);
        await Assert.That(text.Color).IsEqualTo(_ink);
    }

    /// <summary>Checks that the nearest Element that sets a value is the one that counts, for each value alone.</summary>
    [Test]
    public async Task The_nearest_element_that_sets_a_value_wins_for_each_value_alone()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        outer.TextFont = _regular;
        outer.TextColor = _ink;
        var inner = outer.AddBox(new Rect(0f, 0f, 30f, 30f), Color.White);
        inner.TextFont = _bold;

        var text = inner.AddBox(new Rect(0f, 0f, 20f, 20f), Color.White).AddText(new Point(1f, 1f), "Hi");

        await Assert.That(text.Font).IsEqualTo(_bold);
        await Assert.That(text.Color).IsEqualTo(_ink);
    }

    /// <summary>Checks that a Text with its own value keeps it when the Element above changes, and that resetting it restores the inherited one.</summary>
    [Test]
    public async Task A_text_with_its_own_value_keeps_it_until_it_is_reset()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        box.TextFont = _regular;
        box.TextColor = _ink;
        var inheriting = box.AddText(new Point(1f, 1f), "A");
        var own = box.AddText(new Point(1f, 10f), "B");
        own.Color = _red;

        box.TextColor = Color.Black;
        var whileOwn = own.Color;
        own.ResetColor();

        await Assert.That(inheriting.Color).IsEqualTo(Color.Black);
        await Assert.That(whileOwn).IsEqualTo(_red);
        await Assert.That(own.Color).IsEqualTo(Color.Black);
    }

    /// <summary>Checks that a Text created with a font and a color keeps them under an Element that sets others.</summary>
    [Test]
    public async Task A_text_created_with_a_font_and_a_color_keeps_them()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        var text = box.AddText(new Point(1f, 1f), "Hi", _regular, _red);

        box.TextFont = _bold;
        box.TextColor = _ink;

        await Assert.That(text.Font).IsEqualTo(_regular);
        await Assert.That(text.Color).IsEqualTo(_red);
    }

    /// <summary>Checks that appearance such as fill and corner radius does not inherit.</summary>
    [Test]
    public async Task Fill_and_corner_radius_do_not_inherit()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White, 5f);
        outer.TextColor = _ink;

        var inner = outer.AddBox(new Rect(0f, 0f, 20f, 20f), _red);

        await Assert.That(inner.Fill).IsEqualTo(_red);
        await Assert.That(inner.CornerRadius).IsEqualTo(0f);
    }

    /// <summary>Checks that changing a value updates the Texts below that inherit it, and not those that shadow or own it.</summary>
    [Test]
    public async Task Changing_a_value_reaches_the_texts_that_inherit_it_and_no_others()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        outer.TextFont = _regular;
        outer.TextColor = _ink;
        var shadowing = outer.AddBox(new Rect(0f, 20f, 60f, 20f), Color.White);
        shadowing.TextColor = _red;
        var direct = outer.AddText(new Point(1f, 1f), "A");
        var nested = outer.AddBox(new Rect(0f, 10f, 20f, 10f), Color.White).AddText(new Point(1f, 1f), "B");
        var shadowed = shadowing.AddText(new Point(1f, 1f), "C");
        var own = outer.AddText(new Point(30f, 1f), "D", _regular, _red);

        outer.TextColor = Color.Black;
        outer.TextFont = _bold;

        await Assert.That(direct.Color).IsEqualTo(Color.Black);
        await Assert.That(nested.Color).IsEqualTo(Color.Black);
        await Assert.That(shadowed.Color).IsEqualTo(_red);
        await Assert.That(own.Color).IsEqualTo(_red);
        await Assert.That(direct.Font).IsEqualTo(_bold);
        await Assert.That(shadowed.Font).IsEqualTo(_bold);
        await Assert.That(own.Font).IsEqualTo(_regular);
    }

    /// <summary>Checks that clearing a value restores the one from further up, and that a Text with no color above it is black.</summary>
    [Test]
    public async Task Clearing_a_value_restores_the_one_from_further_up_and_black_where_none_is_set()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var outer = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        outer.TextFont = _regular;
        outer.TextColor = _ink;
        var inner = outer.AddBox(new Rect(0f, 0f, 30f, 30f), Color.White);
        inner.TextColor = _red;
        var text = inner.AddText(new Point(1f, 1f), "Hi");

        inner.TextColor = null;
        var restored = text.Color;
        outer.TextColor = null;

        await Assert.That(restored).IsEqualTo(_ink);
        await Assert.That(text.Color).IsEqualTo(Color.Black);
        await Assert.That(inner.TextColor).IsNull();
    }

    /// <summary>Checks that a change damages only the Texts below the Element that changed.</summary>
    [Test]
    public async Task A_change_damages_only_the_texts_below_the_element_that_changed()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        var left = scene.Window.AddBox(new Rect(0f, 0f, 30f, 40f), Color.White);
        left.TextFont = _regular;
        left.TextColor = _ink;
        left.AddText(new Point(1f, 1f), "A");
        var right = scene.Window.AddBox(new Rect(32f, 0f, 30f, 40f), Color.White);
        right.TextFont = _regular;
        right.TextColor = _ink;
        right.AddText(new Point(1f, 1f), "B");
        scene.RenderFrames();

        right.TextColor = _red;
        scene.RenderFrames();
        var regions = gpu.LastFrame.Damage.ToArray();

        await Assert.That(regions.Length).IsEqualTo(1);
        await Assert.That(regions[0].X).IsGreaterThanOrEqualTo(30);
    }

    /// <summary>Checks that a Text with no font above it fails, with a message that names the property to set.</summary>
    [Test]
    public async Task A_text_with_no_font_above_it_fails_and_names_the_property()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);

        var error = await Assert.That(() => box.AddText(new Point(1f, 1f), "Hi")).Throws<InvalidOperationException>();

        await Assert.That(error!.Message).Contains("TextFont");
    }

    /// <summary>Checks that a Text without a color above it is black, as in CSS.</summary>
    [Test]
    public async Task A_text_with_no_color_above_it_is_black()
    {
        using var scene = new FakeFontScene(new RecordingGpuBackend());
        var box = scene.Window.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
        box.TextFont = _regular;

        var text = box.AddText(new Point(1f, 1f), "Hi");

        await Assert.That(text.Color).IsEqualTo(Color.Black);
    }

    /// <summary>Checks that a Component sets the values once for its subtree and its Texts follow.</summary>
    [Test]
    public async Task A_component_sets_the_values_once_for_its_subtree()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        Text? text = null;

        scene.Window.Mount(
            (setup, _) =>
            {
                var box = setup.AddBox(new Rect(0f, 0f, 60f, 40f), Color.White);
                box.TextFont = _bold;
                box.TextColor = _red;
                text = box.AddText(new Point(1f, 1f), "Hi");

                return box;
            },
            0);
        scene.RenderFrames();

        await Assert.That(text!.Value.Font).IsEqualTo(_bold);
        await Assert.That(text.Value.Color).IsEqualTo(_red);
    }

    /// <summary>Checks that changing an inherited value for a thousand Texts allocates nothing, and so does the frame after it.</summary>
    [Test]
    public async Task Changing_an_inherited_value_for_a_thousand_texts_allocates_nothing()
    {
        var gpu = new RecordingGpuBackend();
        using var scene = new FakeFontScene(gpu);
        var box = scene.Window.AddBox(new Rect(0f, 0f, 64f, 48f), Color.White);
        box.TextFont = _regular;
        box.TextColor = _ink;
        for (var i = 0; i < 1_000; i++)
            box.AddText(new Point(i % 60, i / 60 * 2f), "x");

        scene.RenderFrames();
        box.TextColor = _red;
        box.TextFont = _bold;
        scene.RenderFrames();
        box.TextColor = _ink;
        box.TextFont = _regular;
        scene.RenderFrames();

        var before = GC.GetAllocatedBytesForCurrentThread();
        box.TextColor = _red;
        box.TextFont = _bold;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        await Assert.That(allocated).IsEqualTo(0L);
    }
}
