using System.Buffers.Binary;
using System.Runtime.Versioning;
using Gooey;
using Gooey.Platform;
using Gooey.Platform.Windows;
using Gooey.Rendering;
using Gooey.Rendering.D3D12;
using Gooey.Testing;
using HarfBuzzSharp;
using Font = Gooey.Font;

/// <summary>Tests emoji and sequences next to ordinary text as golden images of WARP, with the emoji font of Windows and with a color font of the tests.</summary>
/// <remarks>
/// <para>
/// <c>emoji-sequences.png</c> uses Segoe UI and the color font the tests carry, so it is compared on every machine. It has
/// a flag, which Segoe UI Emoji has none of, and covers layers that are translucent or painted in the Text color.
/// </para>
/// <para>
/// <c>emoji.png</c> shows the artwork of Segoe UI Emoji 1.29, the version of Windows 10 22H2. Other versions of Windows,
/// such as the Windows Server 2025 of the CI runners, draw other artwork, so there that test is skipped.
/// </para>
/// </remarks>
[SupportedOSPlatform("windows10.0.19045")]
public sealed class EmojiGoldenTests
{
    /// <summary>The largest difference allowed in any channel of a golden image, as for the golden images of text.</summary>
    private const int GoldenTolerance = 8;

    /// <summary>The version of Segoe UI Emoji whose artwork <c>emoji.png</c> shows.</summary>
    private const double RecordedEmojiVersion = 1.29;

    /// <summary>The color of the Texts, which tints the letters and plain glyphs only.</summary>
    private static readonly Color _ink = new(0f, 0.45f, 0.2f);

    /// <summary>Checks that emoji and sequences of Segoe UI Emoji next to ordinary text match their stored golden image.</summary>
    [Test]
    public void Emoji_of_windows_next_to_text_match_their_golden_image()
    {
        var version = ReadEmojiVersion();
        Skip.Unless(version == RecordedEmojiVersion, $"The golden image shows Segoe UI Emoji {RecordedEmojiVersion}, and this machine has {version}.");

        using var headless = HeadlessWindow.OpenOnWarp(new PixelSize(300, 84));
        headless.Window.FontFallback = new FontFallbackChain(["Segoe UI Symbol", "Segoe UI Emoji"]);
        headless.Window.AddText(new Point(8f, 8f), "Gooey 😀🚀 ❤️ ok ★ ❤", new Font("Segoe UI", 20f), _ink);
        headless.Window.AddText(new Point(8f, 46f), "👨‍👩‍👧 👍🏽 🏳️‍🌈 1️⃣ 🇸🇪 end", new Font("Segoe UI", 20f), _ink);

        headless.RenderFrames();

        GoldenImage.AssertMatches(headless.Capture(), Path.Combine(AppContext.BaseDirectory, "Golden", "emoji.png"), GoldenTolerance);
    }

    /// <summary>Checks that a flag, a joined couple and color layers next to ordinary text match their stored golden image.</summary>
    [Test]
    public void Emoji_sequences_of_a_color_font_next_to_text_match_their_golden_image()
    {
        using var fonts = new TestEmojiFontSystem();
        var gpu = new Direct3D12Backend { UseWarp = true };
        var platform = new HeadlessPlatform { Fonts = fonts };
        using var window = new Window(platform, gpu, new WindowOptions("Emoji", new PixelSize(300, 84)));
        window.FontFallback = new FontFallbackChain([TestEmojiFontSystem.Family]);
        window.AddText(new Point(8f, 8f), "Gooey 😀 🇸🇪 👨‍👩 ❤️ ok", new Font("Segoe UI", 20f), _ink);
        window.AddText(new Point(8f, 46f), "⭐️ 💬 🇸 🇪 👨 👩 end", new Font("Segoe UI", 20f), _ink);

        platform.RunPendingFrames();
        window.Flush();

        GoldenImage.AssertMatches(gpu.CaptureLastFrame(), Path.Combine(AppContext.BaseDirectory, "Golden", "emoji-sequences.png"), GoldenTolerance);
    }

    /// <summary>Checks that a flag and a joined couple each shape to the one glyph the font has for them.</summary>
    /// <param name="sequence">The sequence.</param>
    [Test]
    [Arguments("🇸🇪")]
    [Arguments("👨‍👩")]
    public async Task A_sequence_the_font_has_a_picture_for_shapes_to_one_glyph(string sequence)
    {
        using var fonts = new TestEmojiFontSystem();
        var gpu = new RecordingGpuBackend();
        var platform = new HeadlessPlatform { Fonts = fonts };
        using var window = new Window(platform, gpu, new WindowOptions("Emoji", new PixelSize(100, 50)));
        window.FontFallback = new FontFallbackChain([TestEmojiFontSystem.Family]);

        window.AddText(new Point(0f, 0f), sequence, new Font("Segoe UI", 20f), _ink);
        platform.RunPendingFrames();
        window.Flush();

        await Assert.That(gpu.LastFrame.Glyphs.Length).IsEqualTo(1);
        await Assert.That(gpu.LastFrame.Glyphs.Span[0].Id).IsNotEqualTo((ushort)0);
    }

    /// <summary>Checks that the font system of Windows measures the ink of a color glyph by its layers, so its Damage covers them.</summary>
    [Test]
    public async Task A_color_glyph_with_no_outline_of_its_own_has_the_ink_of_its_layers()
    {
        using var fonts = new TestEmojiFontSystem();
        var gpu = new RecordingGpuBackend();
        var platform = new HeadlessPlatform { Fonts = fonts };
        using var window = new Window(platform, gpu, new WindowOptions("Emoji", new PixelSize(100, 50)));

        window.AddText(new Point(10f, 10f), "😀", new Font(TestEmojiFontSystem.Family, 20f), _ink);
        platform.RunPendingFrames();
        window.Flush();

        // The face reaches from 1 to 19 pixels across, and from 15 above the baseline at 26 to 3 below it.
        var bounds = gpu.LastFrame.GlyphRuns.Span[0].Bounds;
        await Assert.That(bounds.X <= 11 && bounds.Right >= 29 && bounds.Y <= 11 && bounds.Bottom >= 29).IsTrue();
    }

    /// <summary>Helper: reads the version of the installed Segoe UI Emoji.</summary>
    /// <returns>The revision of its <c>head</c> table, to two decimals.</returns>
    private static double ReadEmojiVersion()
    {
        if (!WindowsFontSystem.Shared.TryFindFace("Segoe UI Emoji", out var face))
            return 0;

        using var blob = Blob.FromFile(face.File.Path);
        using var harfBuzzFace = new Face(blob, face.File.FaceIndex);
        using var head = harfBuzzFace.ReferenceTable(Tag.Parse("head"));

        return Math.Round(BinaryPrimitives.ReadInt32BigEndian(head.AsSpan()[4..]) / 65536.0, 2);
    }
}
