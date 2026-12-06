using System.Runtime.Versioning;
using Gooey;
using Gooey.Diagnostics;
using Gooey.Platform;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;
using Gooey.Testing;

/// <summary>Tests that Direct3D 12 on WARP keeps drawing glyphs when there are more of them than the Glyph Atlas holds.</summary>
/// <remarks>
/// <para>
/// Frames are compared pixel by pixel with references drawn by windows whose atlas never fills, so the tests hold with
/// whatever glyphs the fonts of the machine have. They need Segoe UI, which every Windows has, and the color font the
/// tests carry.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class GlyphAtlasEvictionTests
{
    /// <summary>The size of a window that shows one large glyph.</summary>
    private static readonly PixelSize _glyphWindow = new(320, 320);

    /// <summary>A color that paints nothing.</summary>
    private static readonly Color _clear = new(0f, 0f, 0f, 0f);

    /// <summary>Letters whose glyphs are large, so few of them fill a page.</summary>
    private const string Letters = "ABCDEGHKMNOPQRSUVWXYZ@&%#w";

    /// <summary>Capitals narrow enough that six of them fit a cell, none of which reaches far below the baseline.</summary>
    private const string Capitals = "ABCDEGHKNOPRSUVXYZ";

    /// <summary>Checks that a window that shows more large glyphs over time than the coverage page holds draws each of them.</summary>
    [Test]
    public async Task Glyphs_beyond_what_the_coverage_page_holds_are_drawn_over_many_frames()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_glyphWindow);
        var text = headless.Window.AddText(new Point(8f, 8f), "", new Font("Segoe UI", 220f), Color.Black);
        var samples = new List<(string Content, float Size)>();
        for (var size = 220; size > 184; size -= 3)
        {
            foreach (var letter in Letters)
                samples.Add((letter.ToString(), size));
        }

        // The first samples are shown again at the end, long after later ones took their room.
        samples.AddRange(samples.Take(Letters.Length));

        var differences = new List<int>();
        var evicted = 0;
        for (var i = 0; i < samples.Count; i++)
        {
            Show(text, samples[i].Content, samples[i].Size);
            headless.RenderFrames();
            evicted += Latest(headless.Timeline).Glyphs.Evicted;
            if (i % 13 == 0 || i >= samples.Count - Letters.Length)
            {
                if (!headless.Capture().Pixels.SequenceEqual(RenderAlone(samples[i].Content, samples[i].Size).Pixels))
                    differences.Add(i);
            }
        }

        await Assert.That(differences).IsEmpty();
        await Assert.That(evicted).IsGreaterThan(100);
        await Assert.That(Latest(headless.Timeline).Glyphs.Pages).IsEqualTo(1);
    }

    [System.Runtime.InteropServices.DllImport("ucrtbase.dll")]
    private static extern int _controlfp_s(out uint current, uint newValue, uint mask);

    /// <summary>Probe.</summary>
    /// <param name="mode">Probe.</param>
    /// <returns>Probe.</returns>
    private static async Task StepsAsync(string mode)
    {
        var path = @"C:\Windows\Fonts\segoeui.ttf";
        var report = new List<string>();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        void Mark(string label)
        {
            _controlfp_s(out var fp, 0, 0);
            var seq = GlyphProbe.Sequence(path, new[] { 230f });
            var tag = seq[(seq.IndexOf("A,A=", StringComparison.Ordinal) + 4)..][..4];
            report.Add($"STEP {mode} {label}: A@230={tag} fp={fp:x8} t={clock.ElapsedMilliseconds}ms");
        }

        Mark("s0 cold");
        if (mode == "shaders")
        {
            GlyphProbe.CompileShaders();
            Mark("s1 shaders compiled");
            await Task.Delay(1500);
            Mark("s2 after 1.5s");
        }
        else if (mode == "idle")
        {
            for (var i = 1; i <= 4; i++)
            {
                await Task.Delay(1000);
                Mark($"s{i} idle");
            }
        }
        else
        {
            var platform = new HeadlessPlatform();
            var gpu = new Direct3D12Backend { UseWarp = true };
            var window = new Window(platform, gpu, new WindowOptions("Probe", new PixelSize(320, 320)));
            if (mode == "text")
                window.AddText(new Point(8f, 8f), "ABC", new Font("Segoe UI", 30f), Color.Black);
            else
                window.AddBox(new Rect(8f, 8f, 100f, 100f), Color.Black);

            Mark("s1 window with content");
            platform.RunPendingFrames();
            Mark("s2 frame run");
            window.Flush();
            Mark("s3 flushed");
            await Task.Delay(1000);
            Mark("s4 after 1s");
            window.Dispose();
        }

        throw new InvalidOperationException("RESULT\n" + string.Join("\n", report));
    }

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    [Test]
    public async Task Probe_poll()
    {
        var path = @"C:\Windows\Fonts\segoeui.ttf";
        var clock = System.Diagnostics.Stopwatch.StartNew();
        var report = new List<string>();
        var last = "";
        var collection = false;
        var lastOther = "";
        while (clock.ElapsedMilliseconds < 8000)
        {
            var tag = GlyphProbe.One(path, 230f);
            if (tag != last)
            {
                report.Add($"POLL t={clock.ElapsedMilliseconds}ms A@230={tag}");
                last = tag;
            }

            if (clock.ElapsedMilliseconds >= 2500)
            {
                var other = GlyphProbe.One(path, 209f);
                if (other != lastOther)
                {
                    report.Add($"POLL t={clock.ElapsedMilliseconds}ms A@209={other}");
                    lastOther = other;
                }
            }

            if (!collection && clock.ElapsedMilliseconds >= 600)
            {
                collection = true;
                var info = GlyphProbe.SystemCollection();
                report.Add($"POLL t={clock.ElapsedMilliseconds}ms system collection done after {clock.ElapsedMilliseconds}ms {info}");
            }

            await Task.Delay(10);
        }

        throw new InvalidOperationException("RESULT\n" + string.Join("\n", report));
    }

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    [Test]
    public Task Probe_steps_text() => StepsAsync("text");

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    [Test]
    public Task Probe_steps_box() => StepsAsync("box");

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    [Test]
    public Task Probe_steps_shaders() => StepsAsync("shaders");

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    [Test]
    public Task Probe_steps_idle() => StepsAsync("idle");

    /// <summary>Probe.</summary>
    [Test]
    public async Task Probe_timeline()
    {
        var path = @"C:\Windows\Fonts\segoeui.ttf";
        var sizes = new[] { 230f, 209f };
        var report = new List<string>();
        void Point(string label)
        {
            var here = GlyphProbe.Sequence(path, sizes).Replace("\n", " | ");
            string there = "";
            var thread = new Thread(() => there = GlyphProbe.Sequence(path, sizes).Replace("\n", " | "));
            thread.Start();
            thread.Join();
            report.Add($"TL {label}: test-thread [{here}]\nTL {label}: new-thread  [{there}]");
        }

        Point("p0 cold");
        using (var headless = HeadlessWindow.OpenOnWarp(_glyphWindow))
        {
            headless.Window.AddText(new Point(8f, 8f), "ABC", new Font("Segoe UI", 30f), Color.Black);
            headless.RenderFrames();
            Point("p1 window open and rendered");
        }

        Point("p2 window disposed");
        GC.Collect();
        GC.WaitForPendingFinalizers();
        await Task.Delay(1000);
        Point("p3 after gc and 1s");
        using (var headless = HeadlessWindow.OpenOnWarp(_glyphWindow))
        {
            headless.Window.AddText(new Point(8f, 8f), "ABC", new Font("Segoe UI", 230f), Color.Black);
            headless.RenderFrames();
            Point("p4 second window rendered 230px text");
        }

        throw new InvalidOperationException("RESULT\n" + string.Join("\n", report));
    }

    /// <summary>Probe.</summary>
    [Test]
    public async Task Probe_rasterization_is_deterministic()
    {
        var scene = CoverageScene();
        var probeSizes = new[] { 230f, 213.5f, 212f, 210.5f, 209f, 207.5f };
        var coldSequence = GlyphProbe.Sequence(@"C:\Windows\Fonts\segoeui.ttf", probeSizes);
        using var big = AtlasWindow.Open(scene.Size);
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);
        big.Render();
        var image = big.Capture();
        var sizes = Enumerable.Range(0, 48).Select(static i => 230f - (i * 0.5f)).ToArray();
        var retests = new List<string> { GlyphProbe.Retest("postGrid", @"C:\Windows\Fonts\segoeui.ttf", sizes) };
        var afterGrid = $"total={GlyphProbe.Total} imm={GlyphProbe.Immediate} xt={GlyphProbe.CrossTime}";
        var differences = scene.Differences(image, null);
        await Task.CompletedTask;
        retests.Add(GlyphProbe.Retest("postRefs", @"C:\Windows\Fonts\segoeui.ttf", sizes));

        throw new InvalidOperationException($"RESULT differences=[{string.Join(",", differences)}] afterGrid {afterGrid}; final total={GlyphProbe.Total} imm={GlyphProbe.Immediate} xt={GlyphProbe.CrossTime}\n" + string.Join("\n", GlyphProbe.Log.Where(static l => l.StartsWith("VARIANT")).Take(12)) + "\n" + GlyphProbe.Sequences() + "\n" + string.Join("\n", retests) + "\n" + coldSequence + "\nAFTER\n" + GlyphProbe.Sequence(@"C:\Windows\Fonts\segoeui.ttf", probeSizes));
    }

    /// <summary>
    /// Checks that one frame that needs more glyphs than the coverage page holds draws all of them, back to front with
    /// the Boxes and Images between them, also where a Glyph Run is split between two draw passes.
    /// </summary>
    [Test]
    public async Task One_frame_that_needs_more_glyphs_than_the_coverage_page_holds_draws_all_of_them_in_order()
    {
        var scene = CoverageScene();
        using var big = AtlasWindow.Open(scene.Size);
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);

        big.Render();
        var statistics = big.Latest.Glyphs;
        var image = big.Capture();

        await Assert.That(statistics.ExtraPasses).IsGreaterThan(0);
        await Assert.That(statistics.Evicted).IsGreaterThan(0);
        await Assert.That(scene.Differences(image, null)).IsEmpty();
    }

    /// <summary>
    /// Checks that after glyphs have left the atlas, a change that redraws a small region, and a window resized and
    /// resized back, show the same pixels as the frame that drew everything.
    /// </summary>
    [Test]
    public async Task Damaged_regions_and_a_resized_window_are_drawn_correctly_after_glyphs_were_evicted()
    {
        var scene = CoverageScene();
        using var big = AtlasWindow.Open(scene.Size);
        var marker = scene.AddTo(big.Window, 0, scene.Cells.Count, default);
        big.Render();
        var first = big.Capture();

        // The surface draws into two buffers in turn, so the frame after the first still redraws everything on the second.
        marker.Fill = Color.Black;
        big.Render();

        // Now only the cell the marker covers is redrawn, with glyphs that have left the atlas since they were last drawn.
        marker.Fill = _clear;
        big.Render();
        var damaged = big.Latest;
        var afterDamage = big.Capture();

        big.Window.Resize(new PixelSize(scene.Size.Width, scene.Size.Height - 40));
        big.Render();
        big.Window.Resize(scene.Size);
        big.Render();
        var afterResize = big.Capture();

        await Assert.That(damaged.Glyphs.Rasterized).IsGreaterThan(0);
        await Assert.That(damaged.Glyphs.ExtraPasses).IsEqualTo(0);
        await Assert.That(afterDamage.Pixels.SequenceEqual(first.Pixels)).IsTrue();
        await Assert.That(big.Latest.Glyphs.ExtraPasses).IsGreaterThan(0);
        await Assert.That(afterResize.Pixels.SequenceEqual(first.Pixels)).IsTrue();
    }

    /// <summary>
    /// Checks that a window created after another has filled its atlas, as a surface that is created again after a lost
    /// one is, draws everything with an atlas of its own.
    /// </summary>
    [Test]
    public async Task A_new_surface_draws_everything_after_another_surface_evicted_glyphs()
    {
        var gpu = new Direct3D12Backend { UseWarp = true };
        var scene = CoverageScene();
        using (var old = AtlasWindow.Open(scene.Size, gpu: gpu))
        {
            scene.AddTo(old.Window, 0, scene.Cells.Count, default);
            old.Render();
        }

        using var renewed = AtlasWindow.Open(scene.Size, gpu: gpu);
        scene.AddTo(renewed.Window, 0, scene.Cells.Count, default);
        renewed.Render();

        await Assert.That(scene.Differences(renewed.Capture(), null)).IsEmpty();
    }

    /// <summary>Checks that one frame that needs more color pictures than the color pages hold draws all of them.</summary>
    [Test]
    public async Task One_frame_that_needs_more_color_glyphs_than_the_color_pages_hold_draws_all_of_them_in_order()
    {
        using var fonts = new TestEmojiFontSystem();
        var scene = ColorScene();
        using var big = AtlasWindow.Open(scene.Size, fonts);
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);

        big.Render();
        var statistics = big.Latest.Glyphs;

        await Assert.That(statistics.Pages).IsEqualTo(5);
        await Assert.That(statistics.ExtraPasses).IsGreaterThan(0);
        await Assert.That(scene.Differences(big.Capture(), fonts)).IsEmpty();
    }

    /// <summary>Checks that color pictures leave the color pages for new ones, and come back when they are shown again.</summary>
    [Test]
    public async Task Color_glyphs_beyond_what_the_color_pages_hold_are_drawn_over_many_frames()
    {
        using var fonts = new TestEmojiFontSystem();
        var scene = ColorScene();
        using var small = AtlasWindow.Open(scene.CellSize, fonts);
        var differences = new List<int>();
        var evicted = 0;

        for (var i = 0; i < scene.Cells.Count + 8; i++)
        {
            var cell = i % scene.Cells.Count;
            var shown = scene.AddCell(small.Window, cell, default);
            small.Render();
            evicted += small.Latest.Glyphs.Evicted;
            if (!small.Capture().Pixels.SequenceEqual(scene.RenderAlone(cell, fonts).Pixels))
                differences.Add(i);

            shown.Remove();
        }

        await Assert.That(differences).IsEmpty();
        await Assert.That(evicted).IsGreaterThan(8);
    }

    /// <summary>
    /// Checks that after glyphs have left the atlas, frames whose glyphs are in it allocate nothing on either thread, and
    /// rasterize and upload nothing.
    /// </summary>
    [Test]
    public async Task Frames_whose_glyphs_are_in_the_atlas_allocate_and_upload_nothing_after_evictions()
    {
        using var headless = HeadlessWindow.OpenOnWarp(_glyphWindow);
        var box = headless.Window.AddBox(new Rect(0f, 0f, 320f, 320f), Color.White);
        var churn = headless.Window.AddText(new Point(8f, 8f), "", new Font("Segoe UI", 220f), Color.Black);
        for (var size = 220; size > 184; size -= 3)
        {
            foreach (var letter in Letters)
            {
                Show(churn, letter.ToString(), size);
                headless.RenderFrames();
            }
        }

        Show(churn, "A", 40f);
        headless.Window.AddText(new Point(8f, 200f), "Still here", new Font("Segoe UI", 24f), Color.Black);
        for (var i = 0; i < 40; i++)
            Step(i);

        for (var i = 40; i < 56; i++)
            Step(i);

        var records = new FrameRecord[12];
        var count = headless.Timeline.CopyRecent(records);

        await Assert.That(count).IsEqualTo(12);
        await Assert.That(records.Sum(static frame => frame.UiAllocatedBytes)).IsEqualTo(0);
        await Assert.That(records.Sum(static frame => frame.RenderAllocatedBytes)).IsEqualTo(0);
        await Assert.That(records.Sum(static frame => frame.Glyphs.Rasterized + frame.Glyphs.Evicted + frame.Glyphs.ExtraPasses)).IsEqualTo(0);
        await Assert.That(records.Sum(static frame => frame.Glyphs.UploadedBytes)).IsEqualTo(0);

        void Step(int i)
        {
            box.Fill = i % 2 == 0 ? Color.White : new Color(0.9f, 0.9f, 0.9f);
            headless.RenderFrames();
        }
    }

    /// <summary>Checks that the staging memory a flood of new glyphs needed is not kept.</summary>
    [Test]
    public async Task A_surface_keeps_little_staging_memory_after_a_frame_that_filled_the_atlas()
    {
        var scene = CoverageScene();
        using var big = AtlasWindow.Open(scene.Size);
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);

        big.Render();

        await Assert.That(big.Latest.Glyphs.UploadedBytes).IsGreaterThan(4 * 1024 * 1024);
        await Assert.That(big.Latest.Glyphs.StagingBytes).IsLessThanOrEqualTo(4 * 1024 * 1024);
        await Assert.That(big.Latest.Glyphs.TextureBytes).IsEqualTo(GlyphPageBytes);
    }

    /// <summary>Checks that the Strategy of the backend is asked which rows leave, and that a choice changes no pixel.</summary>
    [Test]
    public async Task The_eviction_strategy_of_the_backend_picks_what_leaves_the_atlas()
    {
        var strategy = new TallestRows();
        var scene = CoverageScene();
        using var big = AtlasWindow.Open(scene.Size, gpu: new Direct3D12Backend { UseWarp = true, GlyphEviction = strategy });
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);

        big.Render();

        await Assert.That(strategy.Selections).IsGreaterThan(0);
        await Assert.That(scene.Differences(big.Capture(), null)).IsEmpty();
    }

    /// <summary>Checks that a Strategy that never picks anything still lets every glyph be drawn.</summary>
    [Test]
    public async Task Glyphs_are_drawn_even_when_the_eviction_strategy_picks_nothing()
    {
        var scene = CoverageScene();
        using var big = AtlasWindow.Open(scene.Size, gpu: new Direct3D12Backend { UseWarp = true, GlyphEviction = new NoRows() });
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);

        big.Render();

        await Assert.That(scene.Differences(big.Capture(), null)).IsEmpty();
    }

    /// <summary>Checks that a Strategy that picks rows the pass draws from fails the frame with a message that names it.</summary>
    [Test]
    public async Task A_strategy_that_picks_a_row_in_use_fails_the_frame()
    {
        var scene = CoverageScene();
        using var big = AtlasWindow.Open(scene.Size, gpu: new Direct3D12Backend { UseWarp = true, GlyphEviction = new EveryRow() });
        scene.AddTo(big.Window, 0, scene.Cells.Count, default);

        await Assert.That(big.Render).Throws<InvalidOperationException>().WithMessageContaining(nameof(EveryRow));
    }

    /// <summary>The bytes of the coverage page.</summary>
    private const long GlyphPageBytes = 2048 * 2048;

    /// <summary>Helper: gets the record of the last presented frame.</summary>
    /// <param name="timeline">The Frame Timeline.</param>
    /// <returns>The record.</returns>
    private static FrameRecord Latest(FrameTimeline timeline) =>
        timeline.TryGetLatest(out var frame) ? frame : throw new InvalidOperationException("No frame was presented.");

    /// <summary>Helper: changes what a Text shows.</summary>
    /// <param name="text">The Text.</param>
    /// <param name="content">The content.</param>
    /// <param name="size">The size of the font, in pixels.</param>
    private static void Show(Text text, string content, float size)
    {
        text.Content = content;
        text.Font = text.Font with { Size = size };
    }

    /// <summary>Helper: draws one Text in a window of its own, whose atlas holds only its glyphs.</summary>
    /// <param name="content">The content.</param>
    /// <param name="size">The size of the font, in pixels.</param>
    /// <returns>The frame.</returns>
    private static FrameImage RenderAlone(string content, float size)
    {
        using var headless = HeadlessWindow.OpenOnWarp(_glyphWindow);
        headless.Window.AddText(new Point(8f, 8f), content, new Font("Segoe UI", size), Color.Black);
        headless.RenderFrames();

        return headless.Capture();
    }

    /// <summary>Helper: builds a grid of Texts of large capitals, each at a size of its own, that together need more than the coverage page.</summary>
    /// <returns>The scene.</returns>
    private static GridScene CoverageScene()
    {
        var cells = new List<(string Content, Font Font)>();
        for (var i = 0; i < 48; i++)
        {
            var content = string.Concat(Enumerable.Range(i * 6, 6).Select(static n => Capitals[n % Capitals.Length]));
            cells.Add((content, new Font("Segoe UI", 230f - (i * 0.5f))));
        }

        return new GridScene(cells, new PixelSize(1200, 240), 3, new Point(8f, -60f));
    }

    /// <summary>Helper: builds a grid of large emoji of the color font of the tests that together need more than the color pages.</summary>
    /// <returns>The scene.</returns>
    private static GridScene ColorScene()
    {
        var cells = new List<(string Content, Font Font)>();
        for (var i = 0; i < 56; i++)
            cells.Add(("\U0001F600", new Font(TestEmojiFontSystem.Family, 300f - (i * 0.5f))));

        return new GridScene(cells, new PixelSize(320, 320), 8, new Point(8f, 8f));
    }

    /// <summary>A grid of cells, each a Text with a translucent Box over part of it, and some with an Image over that.</summary>
    /// <param name="cells">The content and font of each cell.</param>
    /// <param name="cellSize">The size of a cell, in pixels.</param>
    /// <param name="columns">The number of cells beside each other.</param>
    /// <param name="origin">The origin of the Text within its cell.</param>
    private sealed class GridScene(IReadOnlyList<(string Content, Font Font)> cells, PixelSize cellSize, int columns, Point origin)
    {
        /// <summary>The picture of the Images.</summary>
        private readonly Picture _picture = new(new PixelSize(2, 1), [new Rgba32(0, 128, 0, 128), new Rgba32(0, 0, 200, 255)]);

        /// <summary>Gets the content and font of each cell.</summary>
        public IReadOnlyList<(string Content, Font Font)> Cells => cells;

        /// <summary>Gets the size of a cell, in pixels.</summary>
        public PixelSize CellSize => cellSize;

        /// <summary>Gets the size of a window that shows every cell.</summary>
        public PixelSize Size => new(columns * cellSize.Width, (cells.Count + columns - 1) / columns * cellSize.Height);

        /// <summary>Adds some cells to a window, in the grid, and a transparent Box across the first of them.</summary>
        /// <param name="window">The window.</param>
        /// <param name="first">The index of the first cell.</param>
        /// <param name="count">The number of cells.</param>
        /// <param name="at">Where the grid begins.</param>
        /// <returns>The transparent Box.</returns>
        public Box AddTo(Window window, int first, int count, Point at)
        {
            for (var i = first; i < first + count; i++)
                AddCell(window, i, new Point(at.X + (i % columns * cellSize.Width), at.Y + (i / columns * cellSize.Height)));

            return window.AddBox(new Rect(at.X + 20f, at.Y + 40f, 60f, 8f), _clear);
        }

        /// <summary>Adds one cell to a window.</summary>
        /// <param name="window">The window.</param>
        /// <param name="index">The index of the cell.</param>
        /// <param name="at">Where the cell begins.</param>
        /// <returns>The Box that holds the cell, which removes it.</returns>
        public Box AddCell(Window window, int index, Point at)
        {
            var cell = window.AddBox(new Rect(at.X, at.Y, cellSize.Width, cellSize.Height), Color.White);
            var (content, font) = cells[index];
            cell.AddText(origin, content, font, Color.Black);
            cell.AddBox(new Rect(30f, 70f, 140f, 60f), new Color(0.9f, 0.1f, 0.1f, 0.5f), cornerRadius: 12f);
            if (index % 5 == 0)
                window.AddImage(new Rect(at.X + 60f, at.Y + 100f, 90f, 50f), _picture);

            return cell;
        }

        /// <summary>Draws one cell in a window of its own, whose atlas holds only its glyphs.</summary>
        /// <param name="index">The index of the cell.</param>
        /// <param name="fonts">The font system, or <see langword="null"/> for that of Windows.</param>
        /// <returns>The frame.</returns>
        public FrameImage RenderAlone(int index, IFontSystem? fonts)
        {
            using var window = AtlasWindow.Open(cellSize, fonts);
            AddCell(window.Window, index, default);
            window.Render();

            return window.Capture();
        }

        /// <summary>
        /// Lists the cells of a frame of the whole grid that differ from the same cells drawn a few at a time, in windows
        /// whose atlas never fills.
        /// </summary>
        /// <param name="image">The frame of the grid.</param>
        /// <param name="fonts">The font system, or <see langword="null"/> for that of Windows.</param>
        /// <returns>The indexes of the cells that differ.</returns>
        public List<int> Differences(FrameImage image, IFontSystem? fonts)
        {
            var differences = new List<int>();
            for (var first = 0; first < cells.Count; first += columns)
            {
                // A row of cells at a time, with the transparent Box that the first row of the grid has.
                var count = Math.Min(columns, cells.Count - first);
                var row = first / columns;
                using var window = AtlasWindow.Open(new PixelSize(columns * cellSize.Width, cellSize.Height), fonts);
                for (var i = 0; i < count; i++)
                    AddCell(window.Window, first + i, new Point(i * cellSize.Width, 0f));

                window.Render();
                if (window.Latest.Glyphs.Evicted != 0)
                    throw new InvalidOperationException("A reference filled its atlas.");

                var expected = window.Capture();
                for (var i = 0; i < count; i++)
                {
                    if (!Matches(image, expected, i * cellSize.Width, row * cellSize.Height))
                        differences.Add(first + i);
                }
            }

            return differences;
        }

        /// <summary>Gets whether a cell of a frame of the grid has the pixels of a cell of a frame of one row.</summary>
        /// <param name="image">The frame of the grid.</param>
        /// <param name="row">The frame of the row.</param>
        /// <param name="left">The left of the cell in both.</param>
        /// <param name="top">The top of the cell in the frame of the grid.</param>
        /// <returns><see langword="true"/> when every pixel is the same.</returns>
        private bool Matches(FrameImage image, FrameImage row, int left, int top)
        {
            for (var y = 0; y < cellSize.Height; y++)
            {
                var actual = image.Pixels.Slice((((top + y) * image.Size.Width) + left) * 4, cellSize.Width * 4);
                if (!actual.SequenceEqual(row.Pixels.Slice(((y * row.Size.Width) + left) * 4, cellSize.Width * 4)))
                    return false;
            }

            return true;
        }
    }

    /// <summary>A headless window on WARP with a font system of the test's choice.</summary>
    private sealed class AtlasWindow : IDisposable
    {
        /// <summary>The platform that runs the frames.</summary>
        private readonly HeadlessPlatform _platform;

        /// <summary>The backend.</summary>
        private readonly Direct3D12Backend _gpu;

        /// <summary>Creates a window.</summary>
        /// <param name="platform">The platform.</param>
        /// <param name="gpu">The backend.</param>
        /// <param name="size">The client size.</param>
        private AtlasWindow(HeadlessPlatform platform, Direct3D12Backend gpu, PixelSize size)
        {
            _platform = platform;
            _gpu = gpu;
            Window = new Window(platform, gpu, new WindowOptions("Glyph Atlas", size));
        }

        /// <summary>Gets the window.</summary>
        public Window Window { get; }

        /// <summary>Gets the record of the last presented frame.</summary>
        public FrameRecord Latest => GlyphAtlasEvictionTests.Latest(Window.Timeline);

        /// <summary>Opens a window.</summary>
        /// <param name="size">The client size, in physical pixels.</param>
        /// <param name="fonts">The font system, or <see langword="null"/> for that of Windows.</param>
        /// <param name="gpu">The backend, or <see langword="null"/> for one on WARP with the default Strategy.</param>
        /// <returns>The window.</returns>
        public static AtlasWindow Open(PixelSize size, IFontSystem? fonts = null, Direct3D12Backend? gpu = null)
        {
            var platform = fonts is null ? new HeadlessPlatform() : new HeadlessPlatform { Fonts = fonts };

            return new AtlasWindow(platform, gpu ?? new Direct3D12Backend { UseWarp = true }, size);
        }

        /// <summary>Runs the frame the window requested and waits until it is presented.</summary>
        public void Render()
        {
            _platform.RunPendingFrames();
            Window.Flush();
        }

        /// <summary>Copies the pixels of the last presented frame.</summary>
        /// <returns>The pixels.</returns>
        public FrameImage Capture() => _gpu.CaptureLastFrame();

        /// <inheritdoc/>
        public void Dispose() => Window.Dispose();
    }

    /// <summary>A Strategy that evicts the tallest stretch it may, the opposite of what the default tries.</summary>
    private sealed class TallestRows : IGlyphEvictionStrategy
    {
        /// <summary>Gets the number of times rows were picked.</summary>
        public int Selections { get; private set; }

        /// <inheritdoc/>
        public bool TrySelectRows(ReadOnlySpan<GlyphAtlasRow> rows, int height, out int first, out int count)
        {
            first = 0;
            count = 0;
            var best = 0;
            for (var start = 0; start < rows.Length; start++)
            {
                var total = 0;
                var end = start;
                for (; end < rows.Length && !rows[end].IsInUse; end++)
                    total += rows[end].Height;

                if (total >= height && total > best)
                    (first, count, best) = (start, end - start, total);
            }

            if (count == 0)
                return false;

            Selections++;

            return true;
        }
    }

    /// <summary>A Strategy that picks every row, whether or not it may leave.</summary>
    private sealed class EveryRow : IGlyphEvictionStrategy
    {
        /// <inheritdoc/>
        public bool TrySelectRows(ReadOnlySpan<GlyphAtlasRow> rows, int height, out int first, out int count)
        {
            first = 0;
            count = rows.Length;

            return true;
        }
    }

    /// <summary>A Strategy that never picks anything.</summary>
    private sealed class NoRows : IGlyphEvictionStrategy
    {
        /// <inheritdoc/>
        public bool TrySelectRows(ReadOnlySpan<GlyphAtlasRow> rows, int height, out int first, out int count)
        {
            first = 0;
            count = 0;

            return false;
        }
    }
}
