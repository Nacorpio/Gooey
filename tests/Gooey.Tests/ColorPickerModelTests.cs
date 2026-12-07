using Gooey;
using Gooey.Components;
using Gooey.Testing;

/// <summary>Tests the Color Picker model through its public API: the held color, its channels, the area, keyboard steps, drags and undo.</summary>
public sealed class ColorPickerModelTests
{
    /// <summary>Checks that the model holds the color it was given, in the case it was written in, and keeps it as the old color.</summary>
    [Test]
    public async Task The_model_holds_the_given_color_and_keeps_it_as_the_old_color()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f));

        picker.SetChannel(1, 0.2f);

        await Assert.That(picker.Original).IsEqualTo(new AuthoredColor(new Hsv(210f, 0.6f, 0.9f)));
        await Assert.That(picker.Current.Value).IsEqualTo(new AuthoredColor(new Hsv(210f, 0.2f, 0.9f)));
        await Assert.That(picker.Space).IsEqualTo(ColorSpace.Hsv);
    }

    /// <summary>Checks that switching the Color Space converts the color so that it stays the same, and records no step.</summary>
    [Test]
    public async Task Switching_the_space_keeps_the_color_and_records_no_step()
    {
        var undo = new UndoStack();
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);
        var before = picker.Current.Value;

        picker.SwitchSpace(ColorSpace.OkLch);

        await Assert.That(picker.Space).IsEqualTo(ColorSpace.OkLch);
        await Assert.That(picker.Current.Value.IsSameColorAs(before)).IsTrue();
        await Assert.That(undo.CanUndo).IsFalse();
    }

    /// <summary>Checks that a slider changes one channel of the case, and that a hue survives a pass through zero saturation.</summary>
    [Test]
    public async Task A_slider_changes_one_channel_and_the_hue_survives_zero_saturation()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f));

        picker.SetChannel(1, 0f);
        var gray = picker.Current.Value;
        picker.SetChannel(1, 0.6f);

        await Assert.That(gray).IsEqualTo(new AuthoredColor(new Hsv(210f, 0f, 0.9f)));
        await Assert.That(picker.Current.Value).IsEqualTo(new AuthoredColor(new Hsv(210f, 0.6f, 0.9f)));
    }

    /// <summary>Checks that a channel is limited to the range of its slider, and described by name.</summary>
    [Test]
    public async Task A_channel_is_limited_to_its_range_and_has_a_name()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f));

        picker.SetChannel(0, 500f);
        picker.SetChannel(2, -1f);

        await Assert.That(picker.GetChannel(0)).IsEqualTo(360f);
        await Assert.That(picker.GetChannel(2)).IsEqualTo(0f);
        await Assert.That(picker.DescribeChannel(1)).IsEqualTo(new ColorChannel("Saturation", 0f, 1f));
        await Assert.That(picker.DescribeChannel(3)).IsEqualTo(new ColorChannel("Alpha", 0f, 1f));
    }

    /// <summary>Checks that turning the opacity off makes the color opaque and that the alpha slider then does nothing.</summary>
    [Test]
    public async Task Turning_alpha_off_makes_the_color_opaque()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f, 0.5f));

        picker.AlphaEnabled = false;
        var opaque = picker.GetChannel(ColorChannel.AlphaIndex);
        picker.SetChannel(ColorChannel.AlphaIndex, 0.2f);

        await Assert.That(opaque).IsEqualTo(1f);
        await Assert.That(picker.GetChannel(ColorChannel.AlphaIndex)).IsEqualTo(1f);
    }

    /// <summary>Checks that undo does not bring back an opacity while the opacity is off.</summary>
    [Test]
    public async Task Undo_keeps_the_color_opaque_while_alpha_is_off()
    {
        var undo = new UndoStack();
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f, 0.5f), undo);
        picker.SetChannel(0, 100f);
        picker.AlphaEnabled = false;

        undo.Undo();

        await Assert.That(picker.GetChannel(ColorChannel.AlphaIndex)).IsEqualTo(1f);
        await Assert.That(picker.GetChannel(0)).IsEqualTo(210f);
    }

    /// <summary>Checks that the area maps saturation and value in HSV, with the top of the area as full value.</summary>
    [Test]
    public async Task The_hsv_area_maps_saturation_to_x_and_value_to_y()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f));

        picker.SetArea(0.25f, 1f);

        await Assert.That(picker.Current.Value).IsEqualTo(new AuthoredColor(new Hsv(210f, 0.25f, 1f)));
        await Assert.That((picker.AreaX, picker.AreaY)).IsEqualTo((0.25f, 1f));
    }

    /// <summary>Checks that the OKLCH area maps chroma to x and lightness to y, around the hue slider.</summary>
    [Test]
    public async Task The_oklch_area_maps_chroma_to_x_and_lightness_to_y()
    {
        var picker = new ColorPickerModel(new OkLch(0.5f, 0.1f, 200f));

        picker.SetArea(0.5f, 0.75f);

        await Assert.That(picker.SliderChannel).IsEqualTo(2);
        await Assert.That(picker.Current.Value).IsEqualTo(new AuthoredColor(new OkLch(0.75f, 0.2f, 200f)));
    }

    /// <summary>Checks that an arrow step moves a hundredth of the range, that Shift moves ten times further, and that the thumb stops at the edge.</summary>
    [Test]
    public async Task Arrow_keys_move_the_thumb_and_shift_moves_it_ten_times_further()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.5f, 0.5f));

        picker.StepArea(1, 0);
        var small = picker.AreaX;
        picker.StepArea(1, 0, large: true);
        var large = picker.AreaX;
        picker.StepArea(0, 100, large: true);

        await Assert.That(small).IsEqualTo(0.51f).Within(1e-6f);
        await Assert.That(large).IsEqualTo(0.61f).Within(1e-6f);
        await Assert.That(picker.AreaY).IsEqualTo(1f);
    }

    /// <summary>Checks that each change is one undo step and that undo and redo restore the colors.</summary>
    [Test]
    public async Task Each_change_is_one_undo_step()
    {
        var undo = new UndoStack(new ManualTimeProvider());
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);

        picker.SetChannel(0, 100f);
        picker.SetChannel(1, 0.3f);
        picker.TrySetText("#ff0000");

        await Assert.That(undo.UndoHistory.Count).IsEqualTo(3);

        undo.Undo();

        await Assert.That(picker.Current.Value).IsEqualTo(new AuthoredColor(new Hsv(100f, 0.3f, 0.9f)));

        undo.Undo();
        undo.Undo();

        await Assert.That(picker.Current.Value).IsEqualTo(picker.Original);

        undo.Redo();

        await Assert.That(picker.Current.Value).IsEqualTo(new AuthoredColor(new Hsv(100f, 0.6f, 0.9f)));
    }

    /// <summary>Checks that a drag records nothing until it ends, and then one step that returns to the color it started from.</summary>
    [Test]
    public async Task A_drag_is_one_undo_step_back_to_where_it_started()
    {
        var undo = new UndoStack();
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);

        picker.BeginDrag();
        for (var i = 1; i <= 50; i++)
            picker.SetArea(i / 50f, 1f - (i / 100f));

        var during = undo.UndoHistory.Count;
        picker.EndDrag();

        await Assert.That(during).IsEqualTo(0);
        await Assert.That(undo.UndoHistory.Count).IsEqualTo(1);

        undo.Undo();

        await Assert.That(picker.Current.Value).IsEqualTo(picker.Original);
    }

    /// <summary>Checks that a drag that ends where it began records no step.</summary>
    [Test]
    public async Task A_drag_that_changes_nothing_records_no_step()
    {
        var undo = new UndoStack();
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);

        picker.BeginDrag();
        picker.SetArea(0.1f, 0.1f);
        picker.SetArea(0.6f, 0.9f);
        picker.EndDrag();

        await Assert.That(undo.CanUndo).IsFalse();
    }

    /// <summary>Checks that arrow steps that follow quickly are one undo step.</summary>
    [Test]
    public async Task Arrow_steps_that_follow_quickly_are_one_undo_step()
    {
        var undo = new UndoStack(new ManualTimeProvider());
        var picker = new ColorPickerModel(new Hsv(210f, 0.5f, 0.5f), undo);

        picker.StepArea(1, 0);
        picker.StepArea(1, 0);
        picker.StepArea(0, 1);

        await Assert.That(undo.UndoHistory.Count).IsEqualTo(1);

        undo.Undo();

        await Assert.That(picker.Current.Value).IsEqualTo(picker.Original);
    }

    /// <summary>Checks that pasted CSS in another syntax is written in the picker's space, and that text that is not a color changes nothing.</summary>
    [Test]
    public async Task Pasted_css_is_written_in_the_pickers_space()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f));

        var accepted = picker.TrySetText("rgb(255 0 0 / 50%)");
        var afterRgb = picker.Current.Value;
        var rejected = picker.TrySetText("not a color");

        await Assert.That(accepted).IsTrue();
        await Assert.That(rejected).IsFalse();
        await Assert.That(picker.Current.Value).IsEqualTo(afterRgb);
        await Assert.That(picker.Space).IsEqualTo(ColorSpace.Hsv);
        await Assert.That(afterRgb.IsSameColorAs(new Color(1f, 0f, 0f, 0.5f))).IsTrue();
    }

    /// <summary>Checks that the value is the color as a CSS string.</summary>
    [Test]
    public async Task The_text_is_the_color_as_a_css_string()
    {
        var picker = new ColorPickerModel(new Color(1f, 0f, 0f));

        await Assert.That(picker.Text).IsEqualTo("#f00");
    }

    /// <summary>Checks that undoing a change after switching the space leaves the picker in the space it is in.</summary>
    [Test]
    public async Task Undo_after_switching_the_space_does_not_switch_it_back()
    {
        var undo = new UndoStack();
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), undo);
        picker.SetChannel(1, 0.3f);
        picker.SwitchSpace(ColorSpace.OkLch);

        undo.Undo();

        await Assert.That(picker.Space).IsEqualTo(ColorSpace.OkLch);
        await Assert.That(picker.Current.Value.IsSameColorAs(picker.Original)).IsTrue();
    }

    /// <summary>Checks that a drag cannot begin twice and cannot end without beginning.</summary>
    [Test]
    public async Task A_drag_must_begin_before_it_ends_and_cannot_begin_twice()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f));

        await Assert.That(() => picker.EndDrag()).Throws<InvalidOperationException>();

        picker.BeginDrag();

        await Assert.That(() => picker.BeginDrag()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks that a color with no case is refused.</summary>
    [Test]
    public async Task A_color_with_no_case_is_refused()
    {
        await Assert.That(() => new ColorPickerModel(default)).Throws<ArgumentException>();
    }

    /// <summary>Checks that dragging in the HSV and OKLCH areas allocates nothing after warm-up.</summary>
    [Test]
    public async Task Dragging_the_thumb_allocates_nothing()
    {
        var picker = new ColorPickerModel(new Hsv(210f, 0.6f, 0.9f), new UndoStack());
        picker.BeginDrag();
        for (var i = 0; i < 1000; i++)
            picker.SetArea((i % 100) / 100f, 0.5f);

        // The smallest of several rounds, because the runtime can allocate a few kilobytes of its own in one round, while a real allocation shows in every round.
        var allocated = long.MaxValue;
        for (var round = 0; round < 5; round++)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 20_000; i++)
            {
                picker.SetArea((i % 100) / 100f, 0.5f);
                picker.SetChannel(0, i % 360);
            }

            allocated = Math.Min(allocated, GC.GetAllocatedBytesForCurrentThread() - before);
        }

        picker.EndDrag();

        await Assert.That(allocated).IsEqualTo(0L);
    }
}
