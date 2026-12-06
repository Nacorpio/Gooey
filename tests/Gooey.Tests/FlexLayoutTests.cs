using System.Diagnostics.CodeAnalysis;
using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Testing;

/// <summary>
/// Tests that a flex layout places children where CSS flexbox does. Each expected rectangle was taken from Chromium, which
/// laid out the same container and items with the CSS properties the test names (logical properties for padding, margins
/// and direction), so the tests hold the layout to what browsers do rather than to this implementation.
/// </summary>
public sealed class FlexLayoutTests
{
    /// <summary>The size of the windows of these tests.</summary>
    private static readonly PixelSize _size = new(800, 600);

    /// <summary>How far a rectangle may be from the one a browser gives, which snaps sizes to 1/64 of a pixel.</summary>
    private const float Tolerance = 0.02f;

    /// <summary>A row with a gap; an item with no height stretches.</summary>
    [Test]
    public async Task Row_places_items_from_the_start_with_a_gap_and_stretches_across()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 100f), Color.White);
        root.Layout = new FlexLayout { Gap = 10f };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 40f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 100f)),
            (i0, new Rect(0f, 0f, 50f, 20f)),
            (i1, new Rect(60f, 0f, 60f, 100f)),
            (i2, new Rect(130f, 0f, 30f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Free room 200 shared 1:2.</summary>
    [Test]
    public async Task Growing_items_share_the_free_room_by_their_grow_factors()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        Set(i0, FlexLayout.Grow, 1f);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        Set(i1, FlexLayout.Grow, 2f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 50f)),
            (i0, new Rect(0f, 0f, 116.672f, 50f)),
            (i1, new Rect(116.672f, 0f, 183.328f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>A grower with max-width 100 freezes, the other takes the rest.</summary>
    [Test]
    public async Task Growing_stops_at_a_largest_size_and_the_rest_share_what_is_left()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 400f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        Set(i0, FlexLayout.Grow, 1f);
        Set(i0, FlexLayout.MaxWidth, 100f);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        Set(i1, FlexLayout.Grow, 1f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 400f, 50f)),
            (i0, new Rect(0f, 0f, 100f, 50f)),
            (i1, new Rect(100f, 0f, 300f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Overflow 60 taken 1:2 by base size.</summary>
    [Test]
    public async Task Shrinking_is_weighted_by_the_basis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 240f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 100f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 200f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 240f, 50f)),
            (i0, new Rect(0f, 0f, 80f, 50f)),
            (i1, new Rect(80f, 0f, 160f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>The first item stops at min-width 180, the others take the rest of the overflow.</summary>
    [Test]
    public async Task Shrinking_meets_a_minimum_size_and_the_others_shrink_further()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 200f, 0f), Color.Black);
        Set(i0, FlexLayout.MinWidth, 180f);
        var i1 = root.AddBox(new Rect(0f, 0f, 200f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 200f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 50f)),
            (i0, new Rect(0f, 0f, 180f, 50f)),
            (i1, new Rect(180f, 0f, 60f, 50f)),
            (i2, new Rect(240f, 0f, 60f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>min-width auto stops a nested flex item at what it holds (inner box 150).</summary>
    [Test]
    public async Task Shrinking_meets_the_automatic_minimum_of_an_item_that_holds_content()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 100f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 0f, 0f), Color.Black);
        i1.Layout = new FlexLayout();
        var i2 = i1.AddBox(new Rect(0f, 0f, 150f, 10f), Color.Black);
        Set(i2, FlexLayout.Shrink, 0f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 50f)),
            (i0, new Rect(0f, 0f, 50f, 50f)),
            (i1, new Rect(50f, 0f, 150f, 50f)),
            (i2, new Rect(0f, 0f, 150f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Only the item that shrinks gives room.</summary>
    [Test]
    public async Task A_shrink_factor_of_zero_keeps_the_item_at_its_size()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 150f, 0f), Color.Black);
        Set(i0, FlexLayout.Shrink, 0f);
        var i1 = root.AddBox(new Rect(0f, 0f, 150f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 50f)),
            (i0, new Rect(0f, 0f, 150f, 50f)),
            (i1, new Rect(150f, 0f, 50f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>flex-basis wins over width.</summary>
    [Test]
    public async Task Basis_replaces_the_size_the_item_was_given()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 100f, 0f), Color.Black);
        Set(i0, FlexLayout.Grow, 1f);
        Set(i0, FlexLayout.Basis, 40f);
        var i1 = root.AddBox(new Rect(0f, 0f, 100f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 50f)),
            (i0, new Rect(0f, 0f, 200f, 50f)),
            (i1, new Rect(200f, 0f, 100f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>flex: 1 1 0 and flex: 2 1 0.</summary>
    [Test]
    public async Task A_basis_of_zero_with_grow_splits_the_room_by_factors_alone()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 50f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 80f, 0f), Color.Black);
        Set(i0, FlexLayout.Grow, 1f);
        Set(i0, FlexLayout.Basis, 0f);
        var i1 = root.AddBox(new Rect(0f, 0f, 10f, 0f), Color.Black);
        Set(i1, FlexLayout.Grow, 2f);
        Set(i1, FlexLayout.Basis, 0f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 50f)),
            (i0, new Rect(0f, 0f, 100f, 50f)),
            (i1, new Rect(100f, 0f, 200f, 50f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify-content for Start.</summary>
    [Test]
    public async Task Justify_Start_shares_the_free_room_along_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { Gap = 5f, JustifyContent = FlexDistribution.Start };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(0f, 0f, 50f, 40f)),
            (i1, new Rect(55f, 0f, 50f, 40f)),
            (i2, new Rect(110f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify-content for End.</summary>
    [Test]
    public async Task Justify_End_shares_the_free_room_along_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { Gap = 5f, JustifyContent = FlexDistribution.End };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(140f, 0f, 50f, 40f)),
            (i1, new Rect(195f, 0f, 50f, 40f)),
            (i2, new Rect(250f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify-content for Center.</summary>
    [Test]
    public async Task Justify_Center_shares_the_free_room_along_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { Gap = 5f, JustifyContent = FlexDistribution.Center };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(70f, 0f, 50f, 40f)),
            (i1, new Rect(125f, 0f, 50f, 40f)),
            (i2, new Rect(180f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify-content for SpaceBetween.</summary>
    [Test]
    public async Task Justify_SpaceBetween_shares_the_free_room_along_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { Gap = 5f, JustifyContent = FlexDistribution.SpaceBetween };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(0f, 0f, 50f, 40f)),
            (i1, new Rect(125f, 0f, 50f, 40f)),
            (i2, new Rect(250f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify-content for SpaceAround.</summary>
    [Test]
    public async Task Justify_SpaceAround_shares_the_free_room_along_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { Gap = 5f, JustifyContent = FlexDistribution.SpaceAround };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(23.328f, 0f, 50f, 40f)),
            (i1, new Rect(125f, 0f, 50f, 40f)),
            (i2, new Rect(226.656f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify-content for SpaceEvenly.</summary>
    [Test]
    public async Task Justify_SpaceEvenly_shares_the_free_room_along_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { Gap = 5f, JustifyContent = FlexDistribution.SpaceEvenly };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(35f, 0f, 50f, 40f)),
            (i1, new Rect(125f, 0f, 50f, 40f)),
            (i2, new Rect(215f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>One item.</summary>
    [Test]
    public async Task Justify_SpaceBetween_with_one_item_packs_it_at_the_start()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { JustifyContent = FlexDistribution.SpaceBetween };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(0f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Overflow with shrink 0.</summary>
    [Test]
    public async Task Justify_SpaceAround_with_missing_room_centers()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 40f), Color.White);
        root.Layout = new FlexLayout { JustifyContent = FlexDistribution.SpaceAround };
        var i0 = root.AddBox(new Rect(0f, 0f, 80f, 0f), Color.Black);
        Set(i0, FlexLayout.Shrink, 0f);
        var i1 = root.AddBox(new Rect(0f, 0f, 80f, 0f), Color.Black);
        Set(i1, FlexLayout.Shrink, 0f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 40f)),
            (i0, new Rect(0f, 0f, 80f, 40f)),
            (i1, new Rect(80f, 0f, 80f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Overflow with shrink 0.</summary>
    [Test]
    public async Task Justify_End_with_missing_room_overflows_the_start()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 40f), Color.White);
        root.Layout = new FlexLayout { JustifyContent = FlexDistribution.End };
        var i0 = root.AddBox(new Rect(0f, 0f, 80f, 0f), Color.Black);
        Set(i0, FlexLayout.Shrink, 0f);
        var i1 = root.AddBox(new Rect(0f, 0f, 80f, 0f), Color.Black);
        Set(i1, FlexLayout.Shrink, 0f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 40f)),
            (i0, new Rect(-60f, 0f, 80f, 40f)),
            (i1, new Rect(20f, 0f, 80f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-items Stretch.</summary>
    [Test]
    public async Task Align_Stretch_places_items_across_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 60f), Color.White);
        root.Layout = new FlexLayout { AlignItems = LayoutAlignment.Stretch };
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 60f)),
            (i0, new Rect(0f, 0f, 30f, 20f)),
            (i1, new Rect(30f, 0f, 30f, 60f)),
            (i2, new Rect(60f, 0f, 30f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-items Start.</summary>
    [Test]
    public async Task Align_Start_places_items_across_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 60f), Color.White);
        root.Layout = new FlexLayout { AlignItems = LayoutAlignment.Start };
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 60f)),
            (i0, new Rect(0f, 0f, 30f, 20f)),
            (i1, new Rect(30f, 0f, 30f, 0f)),
            (i2, new Rect(60f, 0f, 30f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-items Center.</summary>
    [Test]
    public async Task Align_Center_places_items_across_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 60f), Color.White);
        root.Layout = new FlexLayout { AlignItems = LayoutAlignment.Center };
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 60f)),
            (i0, new Rect(0f, 20f, 30f, 20f)),
            (i1, new Rect(30f, 30f, 30f, 0f)),
            (i2, new Rect(60f, 25f, 30f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-items End.</summary>
    [Test]
    public async Task Align_End_places_items_across_the_axis()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 60f), Color.White);
        root.Layout = new FlexLayout { AlignItems = LayoutAlignment.End };
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 0f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 60f)),
            (i0, new Rect(0f, 40f, 30f, 20f)),
            (i1, new Rect(30f, 60f, 30f, 0f)),
            (i2, new Rect(60f, 50f, 30f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-self.</summary>
    [Test]
    public async Task AlignSelf_overrides_AlignItems_for_one_item()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 60f), Color.White);
        root.Layout = new FlexLayout { AlignItems = LayoutAlignment.Start };
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        Set(i1, FlexLayout.AlignSelf, LayoutAlignment.End);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 20f), Color.Black);
        Set(i2, FlexLayout.AlignSelf, LayoutAlignment.Center);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 60f)),
            (i0, new Rect(0f, 0f, 30f, 20f)),
            (i1, new Rect(30f, 40f, 30f, 20f)),
            (i2, new Rect(60f, 20f, 30f, 20f)))).IsEqualTo(string.Empty);
    }

    /// <summary>max-height on a stretched item.</summary>
    [Test]
    public async Task Stretch_is_limited_by_a_largest_height()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 60f), Color.White);
        root.Layout = new FlexLayout();
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 0f), Color.Black);
        Set(i0, FlexLayout.MaxHeight, 25f);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 0f), Color.Black);
        Set(i1, FlexLayout.MinHeight, 10f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 60f)),
            (i0, new Rect(0f, 0f, 30f, 25f)),
            (i1, new Rect(30f, 0f, 30f, 60f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Asymmetric padding and margins.</summary>
    [Test]
    public async Task Padding_and_margins_use_start_and_end()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 100f), Color.White);
        root.Layout = new FlexLayout { Gap = 4f, Padding = new LayoutThickness(5f, 6f, 7f, 8f) };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 20f), Color.Black);
        Set(i0, FlexLayout.Margin, new LayoutThickness(1f, 2f, 3f, 4f));
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 0f), Color.Black);
        Set(i1, FlexLayout.Margin, new LayoutThickness(10f, 0f, 0f, 0f));
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i2, FlexLayout.Grow, 1f);
        Set(i2, FlexLayout.Margin, new LayoutThickness(0f, 0f, 6f, 0f));

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 100f)),
            (i0, new Rect(6f, 8f, 50f, 20f)),
            (i1, new Rect(73f, 6f, 60f, 86f)),
            (i2, new Rect(137f, 6f, 150f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Content sized: width 50+4+60+padding, height of the tallest + padding.</summary>
    [Test]
    public async Task A_container_with_no_size_wants_its_content_and_padding()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 0f, 0f), Color.White);
        root.Layout = new FlexLayout { Gap = 4f, Padding = new LayoutThickness(5f, 6f, 7f, 8f) };
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        Set(i1, FlexLayout.Margin, new LayoutThickness(0f, 1f, 0f, 2f));

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 126f, 47f)),
            (i0, new Rect(5f, 6f, 50f, 20f)),
            (i1, new Rect(59f, 7f, 60f, 30f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Column with grow.</summary>
    [Test]
    public async Task Column_places_items_downwards_and_grows_along_the_height()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 300f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column, Gap = 10f };
        var i0 = root.AddBox(new Rect(0f, 0f, 0f, 50f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 0f, 50f), Color.Black);
        Set(i1, FlexLayout.Grow, 1f);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 50f), Color.Black);
        Set(i2, FlexLayout.Grow, 2f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 300f)),
            (i0, new Rect(0f, 0f, 100f, 50f)),
            (i1, new Rect(0f, 60f, 100f, 93.328f)),
            (i2, new Rect(0f, 163.328f, 30f, 136.672f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Column shrink with min-height.</summary>
    [Test]
    public async Task Column_shrinks_along_the_height_and_stops_at_a_minimum()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column };
        var i0 = root.AddBox(new Rect(0f, 0f, 0f, 150f), Color.Black);
        Set(i0, FlexLayout.MinHeight, 120f);
        var i1 = root.AddBox(new Rect(0f, 0f, 0f, 150f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 0f, 100f, 120f)),
            (i1, new Rect(0f, 120f, 100f, 80f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Column with center alignment.</summary>
    [Test]
    public async Task Column_aligns_items_across_the_width()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column, Padding = new LayoutThickness(10f, 0f, 0f, 0f), AlignItems = LayoutAlignment.Center };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 20f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(35f, 0f, 40f, 20f)),
            (i1, new Rect(25f, 20f, 60f, 20f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Container 100 wide, five 40x20 items, gaps 10, align-content stretch with room.</summary>
    [Test]
    public async Task Wrap_breaks_items_onto_new_lines_and_stretches_the_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, Gap = 10f };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i4 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 0f, 40f, 20f)),
            (i1, new Rect(50f, 0f, 40f, 20f)),
            (i2, new Rect(0f, 70f, 40f, 20f)),
            (i3, new Rect(50f, 70f, 40f, 20f)),
            (i4, new Rect(0f, 140f, 40f, 20f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-content Start.</summary>
    [Test]
    public async Task Wrap_with_AlignContent_Start_shares_the_room_between_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 6f, AlignContent = FlexDistribution.Start };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i3, FlexLayout.AlignSelf, LayoutAlignment.End);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 0f, 40f, 20f)),
            (i1, new Rect(40f, 0f, 40f, 30f)),
            (i2, new Rect(0f, 36f, 40f, 20f)),
            (i3, new Rect(40f, 46f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-content End.</summary>
    [Test]
    public async Task Wrap_with_AlignContent_End_shares_the_room_between_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 6f, AlignContent = FlexDistribution.End };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i3, FlexLayout.AlignSelf, LayoutAlignment.End);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 144f, 40f, 20f)),
            (i1, new Rect(40f, 144f, 40f, 30f)),
            (i2, new Rect(0f, 180f, 40f, 20f)),
            (i3, new Rect(40f, 190f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-content Center.</summary>
    [Test]
    public async Task Wrap_with_AlignContent_Center_shares_the_room_between_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 6f, AlignContent = FlexDistribution.Center };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i3, FlexLayout.AlignSelf, LayoutAlignment.End);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 72f, 40f, 20f)),
            (i1, new Rect(40f, 72f, 40f, 30f)),
            (i2, new Rect(0f, 108f, 40f, 20f)),
            (i3, new Rect(40f, 118f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-content SpaceBetween.</summary>
    [Test]
    public async Task Wrap_with_AlignContent_SpaceBetween_shares_the_room_between_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 6f, AlignContent = FlexDistribution.SpaceBetween };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i3, FlexLayout.AlignSelf, LayoutAlignment.End);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 0f, 40f, 20f)),
            (i1, new Rect(40f, 0f, 40f, 30f)),
            (i2, new Rect(0f, 180f, 40f, 20f)),
            (i3, new Rect(40f, 190f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-content SpaceAround.</summary>
    [Test]
    public async Task Wrap_with_AlignContent_SpaceAround_shares_the_room_between_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 6f, AlignContent = FlexDistribution.SpaceAround };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i3, FlexLayout.AlignSelf, LayoutAlignment.End);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 36f, 40f, 20f)),
            (i1, new Rect(40f, 36f, 40f, 30f)),
            (i2, new Rect(0f, 144f, 40f, 20f)),
            (i3, new Rect(40f, 154f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>align-content SpaceEvenly.</summary>
    [Test]
    public async Task Wrap_with_AlignContent_SpaceEvenly_shares_the_room_between_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 200f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 6f, AlignContent = FlexDistribution.SpaceEvenly };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i3, FlexLayout.AlignSelf, LayoutAlignment.End);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 200f)),
            (i0, new Rect(0f, 48f, 40f, 20f)),
            (i1, new Rect(40f, 48f, 40f, 30f)),
            (i2, new Rect(0f, 132f, 40f, 20f)),
            (i3, new Rect(40f, 142f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>wrap-reverse.</summary>
    [Test]
    public async Task WrapReverse_puts_the_first_line_at_the_cross_end()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 100f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.WrapReverse, Gap = 5f, AlignItems = LayoutAlignment.Start };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 30f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 100f)),
            (i0, new Rect(0f, 80f, 40f, 20f)),
            (i1, new Rect(45f, 80f, 40f, 20f)),
            (i2, new Rect(0f, 22.5f, 40f, 30f)),
            (i3, new Rect(45f, 42.5f, 40f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>wrap, auto height.</summary>
    [Test]
    public async Task A_wrapping_container_with_no_height_wants_its_lines()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 0f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, LineGap = 3f };
        var i0 = root.AddBox(new Rect(0f, 0f, 60f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 53f)),
            (i0, new Rect(0f, 0f, 60f, 20f)),
            (i1, new Rect(0f, 23f, 60f, 30f)),
            (i2, new Rect(60f, 23f, 30f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Item 150 in 100.</summary>
    [Test]
    public async Task An_item_wider_than_the_line_gets_a_line_of_its_own()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 100f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 150f, 20f), Color.Black);
        Set(i1, FlexLayout.Shrink, 0f);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 100f)),
            (i0, new Rect(0f, 0f, 40f, 20f)),
            (i1, new Rect(0f, 33.328f, 150f, 20f)),
            (i2, new Rect(0f, 66.672f, 40f, 20f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Growers per line.</summary>
    [Test]
    public async Task Wrapped_items_grow_within_their_own_line()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 100f, 100f), Color.White);
        root.Layout = new FlexLayout { Wrap = FlexWrap.Wrap };
        var i0 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        Set(i0, FlexLayout.Grow, 1f);
        var i1 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        Set(i2, FlexLayout.Grow, 1f);
        var i3 = root.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        Set(i3, FlexLayout.Grow, 3f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 100f, 100f)),
            (i0, new Rect(0f, 0f, 60f, 20f)),
            (i1, new Rect(60f, 0f, 40f, 20f)),
            (i2, new Rect(0f, 50f, 45f, 20f)),
            (i3, new Rect(45f, 50f, 55f, 20f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Header, body (sidebar + main column), footer.</summary>
    [Test]
    public async Task An_app_shell_of_nested_flex_containers_fills_the_window()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 800f, 600f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column };
        var i0 = root.AddBox(new Rect(0f, 0f, 0f, 40f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 0f, 0f), Color.Black);
        Set(i1, FlexLayout.Grow, 1f);
        Set(i1, FlexLayout.MinHeight, 0f);
        i1.Layout = new FlexLayout();
        var i2 = i1.AddBox(new Rect(0f, 0f, 200f, 10f), Color.Black);
        Set(i2, FlexLayout.Shrink, 0f);
        var i3 = i1.AddBox(new Rect(0f, 0f, 0f, 0f), Color.Black);
        Set(i3, FlexLayout.Grow, 1f);
        Set(i3, FlexLayout.MinWidth, 0f);
        i3.Layout = new FlexLayout { Direction = FlexDirection.Column };
        var i4 = i3.AddBox(new Rect(0f, 0f, 0f, 30f), Color.Black);
        var i5 = i3.AddBox(new Rect(0f, 0f, 0f, 0f), Color.Black);
        Set(i5, FlexLayout.Grow, 1f);
        Set(i5, FlexLayout.MinHeight, 0f);
        var i6 = i3.AddBox(new Rect(0f, 0f, 0f, 50f), Color.Black);
        var i7 = root.AddBox(new Rect(0f, 0f, 0f, 30f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 800f, 600f)),
            (i0, new Rect(0f, 0f, 800f, 40f)),
            (i1, new Rect(0f, 40f, 800f, 530f)),
            (i2, new Rect(0f, 0f, 200f, 10f)),
            (i3, new Rect(200f, 0f, 600f, 530f)),
            (i4, new Rect(0f, 0f, 600f, 30f)),
            (i5, new Rect(0f, 30f, 600f, 450f)),
            (i6, new Rect(0f, 480f, 600f, 50f)),
            (i7, new Rect(0f, 570f, 800f, 30f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Column: list grows; composer row: field grows, button fixed.</summary>
    [Test]
    public async Task A_chat_layout_puts_the_message_list_above_a_composer_whose_field_grows()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 400f, 500f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column };
        var i0 = root.AddBox(new Rect(0f, 0f, 0f, 0f), Color.Black);
        Set(i0, FlexLayout.Grow, 1f);
        Set(i0, FlexLayout.MinHeight, 0f);
        var i1 = root.AddBox(new Rect(0f, 0f, 0f, 48f), Color.Black);
        i1.Layout = new FlexLayout { Gap = 8f, Padding = new LayoutThickness(8f, 8f, 8f, 8f), AlignItems = LayoutAlignment.Center };
        var i2 = i1.AddBox(new Rect(0f, 0f, 0f, 32f), Color.Black);
        Set(i2, FlexLayout.Grow, 1f);
        Set(i2, FlexLayout.MinWidth, 0f);
        var i3 = i1.AddBox(new Rect(0f, 0f, 32f, 32f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 400f, 500f)),
            (i0, new Rect(0f, 0f, 400f, 452f)),
            (i1, new Rect(0f, 452f, 400f, 48f)),
            (i2, new Rect(8f, 8f, 344f, 32f)),
            (i3, new Rect(360f, 8f, 32f, 32f)))).IsEqualTo(string.Empty);
    }

    /// <summary>direction: rtl on a row.</summary>
    [Test]
    public async Task Rtl_mirrors_a_row_with_padding_and_margins()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 200f), Color.White);
        root.Layout = new FlexLayout { Gap = 4f, Padding = new LayoutThickness(5f, 6f, 7f, 8f), AlignItems = LayoutAlignment.Start };
        root.FlowDirection = FlowDirection.Rtl;
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 20f), Color.Black);
        Set(i0, FlexLayout.Margin, new LayoutThickness(1f, 2f, 3f, 4f));
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i2, FlexLayout.Grow, 1f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 200f)),
            (i0, new Rect(244f, 8f, 50f, 20f)),
            (i1, new Rect(177f, 6f, 60f, 30f)),
            (i2, new Rect(7f, 6f, 166f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>direction: rtl on a column.</summary>
    [Test]
    public async Task Rtl_mirrors_a_column_with_padding_and_margins()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 200f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column, Gap = 4f, Padding = new LayoutThickness(5f, 6f, 7f, 8f), AlignItems = LayoutAlignment.Start };
        root.FlowDirection = FlowDirection.Rtl;
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 20f), Color.Black);
        Set(i0, FlexLayout.Margin, new LayoutThickness(1f, 2f, 3f, 4f));
        var i1 = root.AddBox(new Rect(0f, 0f, 60f, 30f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        Set(i2, FlexLayout.Grow, 1f);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 200f)),
            (i0, new Rect(244f, 8f, 50f, 20f)),
            (i1, new Rect(235f, 36f, 60f, 30f)),
            (i2, new Rect(255f, 70f, 40f, 122f)))).IsEqualTo(string.Empty);
    }

    /// <summary>direction rtl column wrap.</summary>
    [Test]
    public async Task Rtl_mirrors_wrapped_lines_of_a_column()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 200f, 100f), Color.White);
        root.Layout = new FlexLayout { Direction = FlexDirection.Column, Wrap = FlexWrap.Wrap, Gap = 5f, AlignItems = LayoutAlignment.Start };
        root.FlowDirection = FlowDirection.Rtl;
        var i0 = root.AddBox(new Rect(0f, 0f, 30f, 40f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 30f, 40f), Color.Black);
        var i2 = root.AddBox(new Rect(0f, 0f, 50f, 40f), Color.Black);
        var i3 = root.AddBox(new Rect(0f, 0f, 20f, 10f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 200f, 100f)),
            (i0, new Rect(170f, 0f, 30f, 40f)),
            (i1, new Rect(170f, 45f, 30f, 40f)),
            (i2, new Rect(57.5f, 0f, 50f, 40f)),
            (i3, new Rect(87.5f, 45f, 20f, 10f)))).IsEqualTo(string.Empty);
    }

    /// <summary>justify end in rtl.</summary>
    [Test]
    public async Task Rtl_justify_end_goes_to_the_left()
    {
        using var headless = new Scene();
        var root = headless.Window.AddBox(new Rect(0f, 0f, 300f, 40f), Color.White);
        root.Layout = new FlexLayout { JustifyContent = FlexDistribution.End };
        root.FlowDirection = FlowDirection.Rtl;
        var i0 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var i1 = root.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);

        await Assert.That(Mismatches(
            (root, new Rect(0f, 0f, 300f, 40f)),
            (i0, new Rect(50f, 0f, 50f, 40f)),
            (i1, new Rect(0f, 0f, 50f, 40f)))).IsEqualTo(string.Empty);
    }

    /// <summary>Checks that a flow direction on the window mirrors a layout, and that setting it back restores the first positions.</summary>
    [Test]
    public async Task A_flow_direction_on_the_window_mirrors_the_layout_and_back()
    {
        using var headless = new Scene();
        headless.Window.Layout = new FlexLayout { Gap = 10f, Padding = new LayoutThickness(4f, 0f, 8f, 0f) };
        var a = headless.Window.AddBox(new Rect(0f, 0f, 50f, 20f), Color.Black);
        var b = headless.Window.AddBox(new Rect(0f, 0f, 70f, 20f), Color.Black);
        var before = (a.LayoutBounds, b.LayoutBounds);

        headless.Window.FlowDirection = FlowDirection.Rtl;
        var mirrored = (a.LayoutBounds, b.LayoutBounds);
        headless.Window.FlowDirection = FlowDirection.Ltr;
        var restored = (a.LayoutBounds, b.LayoutBounds);

        await Assert.That(before).IsEqualTo((new Rect(4f, 0f, 50f, 20f), new Rect(64f, 0f, 70f, 20f)));
        await Assert.That(mirrored).IsEqualTo((new Rect(800f - 4f - 50f, 0f, 50f, 20f), new Rect(800f - 4f - 50f - 10f - 70f, 0f, 70f, 20f)));
        await Assert.That(restored).IsEqualTo(before);
    }

    /// <summary>Checks that a flow direction on an Element reaches its descendants, that one of their own wins, and that the Element itself is placed by its parent.</summary>
    [Test]
    public async Task A_flow_direction_applies_to_a_subtree_until_a_descendant_sets_another()
    {
        using var headless = new Scene();
        headless.Window.Layout = new FlexLayout();
        var side = headless.Window.AddBox(new Rect(0f, 0f, 100f, 0f), Color.White);
        var panel = headless.Window.AddBox(new Rect(0f, 0f, 300f, 0f), Color.White);
        panel.Layout = new FlexLayout();
        var inherits = panel.AddBox(new Rect(0f, 0f, 40f, 10f), Color.Black);
        var inner = panel.AddBox(new Rect(0f, 0f, 100f, 10f), Color.Black);
        inner.Layout = new FlexLayout { JustifyContent = FlexDistribution.End };
        var deep = inner.AddBox(new Rect(0f, 0f, 20f, 10f), Color.Black);
        var own = panel.AddBox(new Rect(0f, 0f, 100f, 10f), Color.Black);
        own.Layout = new FlexLayout { JustifyContent = FlexDistribution.End };
        own.FlowDirection = FlowDirection.Ltr;
        var ownChild = own.AddBox(new Rect(0f, 0f, 20f, 10f), Color.Black);

        panel.FlowDirection = FlowDirection.Rtl;

        await Assert.That(side.LayoutBounds.X).IsEqualTo(0f);
        await Assert.That(panel.LayoutBounds.X).IsEqualTo(100f);
        await Assert.That(inherits.LayoutBounds.X).IsEqualTo(260f);
        await Assert.That(inner.LayoutBounds.X).IsEqualTo(160f);
        await Assert.That(deep.LayoutBounds.X).IsEqualTo(0f);
        await Assert.That(own.LayoutBounds.X).IsEqualTo(60f);
        await Assert.That(ownChild.LayoutBounds.X).IsEqualTo(80f);
        await Assert.That(panel.FlowDirection).IsEqualTo(FlowDirection.Rtl);
        await Assert.That(inner.FlowDirection).IsEqualTo(FlowDirection.Inherit);
    }

    /// <summary>Checks that a flow direction presents a frame with the mirrored drawing, and that setting the one it has presents none.</summary>
    [Test]
    public async Task A_flow_direction_presents_a_frame_only_when_it_changes()
    {
        using var headless = new Scene();
        headless.Window.Layout = new FlexLayout();
        headless.Window.AddBox(new Rect(0f, 0f, 100f, 50f), Color.Black);
        headless.RenderFrames();
        var first = headless.Gpu.LastFrame.Quads.Span[0].Bounds;

        headless.Window.FlowDirection = FlowDirection.Rtl;
        headless.RenderFrames();
        var mirrored = headless.Gpu.LastFrame.Quads.Span[0].Bounds;
        var presented = headless.Window.Timeline.FramesPresented;
        headless.Window.FlowDirection = FlowDirection.Rtl;
        headless.RenderFrames();

        await Assert.That(first).IsEqualTo(new Rect(0f, 0f, 100f, 50f));
        await Assert.That(mirrored).IsEqualTo(new Rect(700f, 0f, 100f, 50f));
        await Assert.That(headless.Window.Timeline.FramesPresented).IsEqualTo(presented);
    }

    /// <summary>Checks that a flow direction does not change what a layout measures.</summary>
    [Test]
    public async Task A_flow_direction_does_not_change_sizes()
    {
        using var headless = new Scene();
        var row = headless.Window.AddBox(new Rect(0f, 0f, 0f, 0f), Color.White);
        row.Layout = new FlexLayout { Gap = 3f, Padding = new LayoutThickness(1f, 2f, 3f, 4f) };
        row.AddBox(new Rect(0f, 0f, 30f, 10f), Color.Black);
        row.AddBox(new Rect(0f, 0f, 40f, 20f), Color.Black);
        var ltr = row.LayoutBounds;

        row.FlowDirection = FlowDirection.Rtl;

        await Assert.That(row.LayoutBounds).IsEqualTo(ltr);
        await Assert.That(ltr).IsEqualTo(new Rect(0f, 0f, 77f, 26f));
    }

    /// <summary>Checks that changing a value a flex layout reads lays the parent out again.</summary>
    [Test]
    public async Task Changing_a_flex_value_lays_the_parent_out_again()
    {
        using var headless = new Scene();
        var row = headless.Window.AddBox(new Rect(0f, 0f, 200f, 20f), Color.White);
        row.Layout = new FlexLayout();
        var a = row.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var b = row.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var before = b.LayoutBounds;

        Set(a, FlexLayout.Grow, 1f);
        var grown = (a.LayoutBounds, b.LayoutBounds);
        Set(a, FlexLayout.Margin, new LayoutThickness(10f, 0f, 20f, 0f));

        await Assert.That(before).IsEqualTo(new Rect(50f, 0f, 50f, 20f));
        await Assert.That(grown).IsEqualTo((new Rect(0f, 0f, 150f, 20f), new Rect(150f, 0f, 50f, 20f)));
        await Assert.That(a.LayoutBounds).IsEqualTo(new Rect(10f, 0f, 120f, 20f));
        await Assert.That(b.LayoutBounds).IsEqualTo(new Rect(150f, 0f, 50f, 20f));
    }

    /// <summary>Checks that the gap shorthand sets both gaps, and that each can be set alone.</summary>
    [Test]
    public async Task The_gap_shorthand_sets_the_gaps_between_items_and_between_lines()
    {
        var both = new FlexLayout { Gap = 6f };
        var lines = new FlexLayout { Gap = 6f, LineGap = 2f };

        await Assert.That((both.ItemGap, both.LineGap, both.Gap)).IsEqualTo((6f, 6f, 6f));
        await Assert.That((lines.ItemGap, lines.LineGap)).IsEqualTo((6f, 2f));
        await Assert.That(both with { Gap = 1f }).IsEqualTo(new FlexLayout { Gap = 1f });
    }

    /// <summary>Checks that a distance that is negative, infinite or not a number is refused.</summary>
    /// <param name="value">The distance.</param>
    [Test]
    [Arguments(-1f)]
    [Arguments(float.NaN)]
    [Arguments(float.PositiveInfinity)]
    public async Task A_distance_that_is_no_extent_is_refused(float value)
    {
        await Assert.That(() => new FlexLayout { Gap = value }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new FlexLayout { ItemGap = value }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new FlexLayout { LineGap = value }).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => new FlexLayout { Padding = new LayoutThickness(0f, 0f, value, 0f) }).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks that factors that are negative or not a number count as zero and a basis that is not a number is ignored.</summary>
    [Test]
    public async Task Values_that_make_no_sense_count_as_the_defaults()
    {
        using var headless = new Scene();
        var row = headless.Window.AddBox(new Rect(0f, 0f, 200f, 20f), Color.White);
        row.Layout = new FlexLayout();
        var a = row.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        var b = row.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        Set(a, FlexLayout.Grow, -3f);
        Set(b, FlexLayout.Grow, float.NaN);
        Set(b, FlexLayout.Basis, float.NaN);

        await Assert.That((a.LayoutBounds.Width, b.LayoutBounds.X, b.LayoutBounds.Width)).IsEqualTo((50f, 50f, 50f));
    }

    /// <summary>Checks that a container of many items, more than fit the scratch space on the stack, still lays out as CSS does.</summary>
    [Test]
    public async Task A_container_of_many_items_places_them_all()
    {
        using var headless = new Scene();
        var row = headless.Window.AddBox(new Rect(0f, 0f, 500f, 20f), Color.White);
        row.Layout = new FlexLayout { Wrap = FlexWrap.Wrap, Gap = 1f, LineGap = 0f };
        var items = new List<Box>();
        for (var i = 0; i < 100; i++)
            items.Add(row.AddBox(new Rect(0f, 0f, 9f, 5f), Color.Black));

        await Assert.That(items[0].LayoutBounds).IsEqualTo(new Rect(0f, 0f, 9f, 5f));
        await Assert.That(items[49].LayoutBounds).IsEqualTo(new Rect(490f, 0f, 9f, 5f));
        await Assert.That(items[99].LayoutBounds).IsEqualTo(new Rect(490f, 10f, 9f, 5f));
    }

    /// <summary>Checks that no public member of the layout API says left or right, so every layout can mirror.</summary>
    [Test]
    [RequiresUnreferencedCode("Reads the public API of the layout by reflection.")]
    public async Task No_public_member_of_the_layout_API_names_a_physical_side()
    {
        var names = new List<string>();
        foreach (var type in typeof(Window).Assembly.GetExportedTypes())
        {
            if (!type.Name.StartsWith("Layout", StringComparison.Ordinal) && !type.Name.StartsWith("ILayout", StringComparison.Ordinal) && !type.Name.StartsWith("Flex", StringComparison.Ordinal)
                && !type.Name.StartsWith("Flow", StringComparison.Ordinal) && type.Name != nameof(StackLayout))
            {
                continue;
            }

            Add(names, type.Name);
            foreach (var member in type.GetMembers())
            {
                if (member.DeclaringType == type)
                    Add(names, $"{type.Name}.{member.Name}");
            }
        }

        await Assert.That(names).IsEmpty();
    }

    /// <summary>Checks that laying out a dense window of nested flex Elements again allocates nothing on the UI thread once warm.</summary>
    [Test]
    public async Task Laying_out_a_dense_window_of_nested_flex_Elements_allocates_nothing_once_warm()
    {
        using var headless = new Scene();
        headless.Window.Layout = new FlexLayout { Gap = 4f };
        var dots = new List<Box>();
        for (var c = 0; c < 6; c++)
        {
            var column = headless.Window.AddBox(new Rect(0f, 0f, 120f, 0f), Color.White);
            column.Layout = new FlexLayout { Direction = FlexDirection.Column, Gap = 1f, Padding = new LayoutThickness(2f) };
            Set(column, FlexLayout.Grow, 1f);
            for (var r = 0; r < 40; r++)
            {
                var row = column.AddBox(new Rect(0f, 0f, 0f, 0f), new Color(0.9f, 0.9f, 0.9f));
                row.Layout = new FlexLayout { Gap = 2f, AlignItems = LayoutAlignment.Center, Wrap = r % 3 == 0 ? FlexWrap.Wrap : FlexWrap.NoWrap };
                dots.Add(row.AddBox(new Rect(0f, 0f, 6f, 6f), Color.Black));
                var label = row.AddBox(new Rect(0f, 0f, 0f, 12f), Color.Black);
                Set(label, FlexLayout.Grow, 1f);
                Set(label, FlexLayout.MinWidth, 0f);
                row.AddText(default, "Agent run", new Font("Latin", 8f), Color.Black);
            }
        }

        headless.RenderFrames();
        var dot = dots[7];
        for (var i = 1; i <= 30; i++)
        {
            dot.Bounds = new Rect(0f, 0f, 6f + (i % 4), 6f + (i % 4));
            if (i % 5 == 0)
                headless.Window.FlowDirection = i % 10 == 0 ? FlowDirection.Ltr : FlowDirection.Rtl;

            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Window.Timeline.CopyRecent(frames);
        var steady = frames.Take(count).Skip(14).ToArray();

        await Assert.That(count).IsGreaterThan(30);
        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Checks that on a dense window neither a steady frame nor one that lays nested flex Elements out again allocates on either thread.</summary>
    [Test]
    [SupportedOSPlatform("windows10.0.19045")]
    public async Task Laying_out_a_dense_window_of_nested_flex_Elements_allocates_nothing_on_Warp()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_size);
        headless.Window.Layout = new FlexLayout { Gap = 4f };
        var dots = new List<Box>();
        for (var c = 0; c < 6; c++)
        {
            var column = headless.Window.AddBox(new Rect(0f, 0f, 120f, 0f), Color.White);
            column.Layout = new FlexLayout { Direction = FlexDirection.Column, Gap = 1f, Padding = new LayoutThickness(2f) };
            Set(column, FlexLayout.Grow, 1f);
            for (var r = 0; r < 40; r++)
            {
                var row = column.AddBox(new Rect(0f, 0f, 0f, 0f), new Color(0.9f, 0.9f, 0.9f));
                row.Layout = new FlexLayout { Gap = 2f, AlignItems = LayoutAlignment.Center };
                dots.Add(row.AddBox(new Rect(0f, 0f, 6f, 6f), Color.Black));
                row.AddText(default, "Agent run", new Font("Segoe UI", 8f), Color.Black);
            }
        }

        headless.RenderFrames();
        var dot = dots[7];
        for (var i = 1; i <= 30; i++)
        {
            dot.Bounds = new Rect(0f, 0f, 6f + (i % 4), 6f + (i % 4));
            headless.RenderFrames();
        }

        var frames = new FrameRecord[64];
        var count = headless.Timeline.CopyRecent(frames);
        var steady = frames.Take(count).Skip(14).ToArray();

        await Assert.That(steady.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(steady.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
    }

    /// <summary>Checks that a layout can ask what a child holds apart from the size it was given, and that the answer follows a change.</summary>
    [Test]
    public async Task A_layout_asks_what_a_child_holds_apart_from_its_given_size()
    {
        using var headless = new Scene();
        var probe = new ProbeLayout();
        var parent = headless.Window.AddBox(new Rect(0f, 0f, 400f, 100f), Color.White);
        parent.Layout = probe;
        var child = parent.AddBox(new Rect(0f, 0f, 50f, 0f), Color.Black);
        child.Layout = new FlexLayout();
        var content = child.AddBox(new Rect(0f, 0f, 150f, 10f), Color.Black);

        _ = parent.LayoutBounds;
        var held = probe.Held;
        content.Bounds = new Rect(0f, 0f, 170f, 10f);
        _ = parent.LayoutBounds;
        var again = probe.Held;

        await Assert.That(held).IsEqualTo(new LayoutSize(150f, 10f));
        await Assert.That(again).IsEqualTo(new LayoutSize(170f, 10f));
    }

    /// <summary>Helper: collects a name that says left or right.</summary>
    /// <param name="names">The names found so far.</param>
    /// <param name="name">The name to check.</param>
    private static void Add(List<string> names, string name)
    {
        if (name.Contains("Left", StringComparison.OrdinalIgnoreCase) || name.Contains("Right", StringComparison.OrdinalIgnoreCase))
            names.Add(name);
    }

    /// <summary>Helper: sets a value an Element has for the layout of its parent.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="box">The Box.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    private static void Set<T>(Box box, LayoutProperty<T> property, T value) => ((Element)box).SetLayoutValue(property, value);

    /// <summary>Helper: lists the Boxes that are not where they were expected.</summary>
    /// <param name="expectations">The Boxes and the rectangles they should have, from their parents.</param>
    /// <returns>One line for each Box that is elsewhere, or an empty text.</returns>
    private static string Mismatches(params (Box Box, Rect Expected)[] expectations)
    {
        var lines = new List<string>();
        for (var i = 0; i < expectations.Length; i++)
        {
            var (box, expected) = expectations[i];
            var actual = box.LayoutBounds;
            if (Math.Abs(actual.X - expected.X) > Tolerance || Math.Abs(actual.Y - expected.Y) > Tolerance
                || Math.Abs(actual.Width - expected.Width) > Tolerance || Math.Abs(actual.Height - expected.Height) > Tolerance)
            {
                lines.Add($"#{i}: expected {expected}, got {actual}");
            }
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>A window of a headless platform with fake fonts, so the tests of boxes run on any operating system.</summary>
    private sealed class Scene : IDisposable
    {
        /// <summary>The platform that runs the frames of the window.</summary>
        private readonly HeadlessPlatform _platform = new() { Fonts = new FakeFontSystem().Install("Latin", static c => c is >= 0x20 and < 0x7F, 500, 800, -200), PictureDecoder = new NoPictures() };

        /// <summary>Opens a window of the size of these tests.</summary>
        public Scene() => Window = new Window(_platform, Gpu, new WindowOptions("Flex", _size));

        /// <summary>Gets the recording backend.</summary>
        public RecordingGpuBackend Gpu { get; } = new();

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Runs the requested frame and waits until it is presented.</summary>
        public void RenderFrames()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }

    /// <summary>A decoder for platforms without one, as these tests show no pictures.</summary>
    private sealed class NoPictures : IPictureDecoder
    {
        /// <inheritdoc/>
        public Picture Decode(ReadOnlySpan<byte> encoded) => throw new NotSupportedException("These tests decode no pictures.");
    }

    /// <summary>A layout that measures what its first child holds, for the test of that question.</summary>
    private sealed record ProbeLayout : ILayout
    {
        /// <summary>Gets or sets what the first child held when it was measured.</summary>
        public LayoutSize Held { get; set; }

        /// <inheritdoc/>
        public LayoutSize Measure(LayoutChildren children, LayoutConstraints constraints) => new(constraints.MaxWidth, constraints.MaxHeight);

        /// <inheritdoc/>
        public void Arrange(LayoutChildren children, LayoutSize size)
        {
            Held = children[0].MeasureContent(LayoutConstraints.Unbounded, LayoutAxis.Horizontal);
            children[0].Arrange(new LayoutRect(0f, 0f, 50f, 10f));
        }
    }
}
