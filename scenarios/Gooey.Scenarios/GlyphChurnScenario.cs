using System.Text;

namespace Gooey.Scenarios;

/// <summary>A dense window whose lines of text change size and script from step to step, which keeps the Glyph Atlas turning over.</summary>
/// <remarks>
/// <para>
/// Each step rewrites every line. Most steps show lines of small and middle sizes; the last step of each cycle is a
/// poster of large lines, which reach past the window and need more glyphs than the atlas holds in one frame.
/// </para>
/// <para>
/// The Scenario needs Segoe UI. The other scripts and the emoji are drawn with the fonts of the Fallback Chain the
/// machine has, and as missing-glyph boxes where it has none.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(GlyphChurnScenario.WindowSize);
/// var scenario = new GlyphChurnScenario(headless.Window);
/// scenario.Show(0);
/// headless.RenderFrames();
/// </code>
/// </example>
public sealed class GlyphChurnScenario
{
    /// <summary>The number of steps of a cycle, the last of which is the poster.</summary>
    public const int StepsPerCycle = 16;

    /// <summary>The number of lines.</summary>
    private const int Lines = 36;

    /// <summary>The distance between the tops of two lines, in pixels.</summary>
    private const int LineSpacing = 30;

    /// <summary>The number of characters a line reaches at least.</summary>
    private const int LineLength = 100;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>A sentence or a sample of characters of each script.</summary>
    private static readonly string[] _scripts =
    [
        "The quick brown fox jumps over the lazy dog, 0123456789!?",
        "Zażółć gęślą jaźń. ÆØÅæøå ÑñÇçßÞþÐð ŐőŰű ČčŠšŽž",
        "Ξεσκεπάζω την ψυχοφθόρα βδελυγμία. ΑΒΓΔΕΖΗΘΙΚΛΜ",
        "Съешь же ещё этих мягких французских булок, да выпей чаю.",
        "דג סקרן שט בים מאוכזב ולפתע מצא לו חברה",
        "نص حكيم له سر قاطع وذو شأن عظيم",
        "Բել դղյակի ձախ ժամն օֆ ազգությանը ցպահանջ",
        "აბგდევზთიკლმნოპჟრსტუფქღყშჩცძწჭხჯჰ",
        "ऋषियों को सताने वाले दुष्ट राक्षसों के राजा रावण",
        "เป็นมนุษย์สุดประเสริฐเลิศคุณค่า กว่าบรรดาฝูงสัตว์",
        "天地玄黄宇宙洪荒日月盈昃辰宿列张寒来暑往秋收冬藏",
        "いろはにほへとちりぬるをわかよたれそアイウエオカキクケコ",
        "다람쥐 헌 쳇바퀴에 타고파. 키스의 고유조건은",
        "★☆♠♣♥♦→←↑↓∑∫√∞≈≠≤≥±×÷€£¥©®™",
        "Ship it 😀🚀☕ 👨‍👩‍👧 👍🏽 ❤️ 1️⃣",
    ];

    /// <summary>The lines, from the top.</summary>
    private readonly Text[] _lines = new Text[Lines];

    /// <summary>Creates a Scenario with empty lines in a window.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>.</param>
    public GlyphChurnScenario(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        for (var i = 0; i < Lines; i++)
            _lines[i] = window.AddText(new Point(4f, i * LineSpacing), "", new Font("Segoe UI", 12f), Color.Black);
    }

    /// <summary>Changes every line to what it shows at a step, which depends on the step alone.</summary>
    /// <param name="step">The step, counting from <c>0</c>.</param>
    public void Show(int step)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(step);

        var isPoster = step % StepsPerCycle == StepsPerCycle - 1;
        for (var i = 0; i < Lines; i++)
        {
            var size = isPoster ? 90f + (i * 2.5f) + (step / StepsPerCycle % 2) : 9f + (((step * 7) + (i * 3)) % 48) + (step % 4 * 0.25f);
            var line = _lines[i];
            line.Font = line.Font with { Size = size };
            line.Content = Repeat(_scripts[(step + i) % _scripts.Length]);
        }
    }

    /// <summary>Repeats a sample until it is as long as a line.</summary>
    /// <param name="sample">The sample.</param>
    /// <returns>The line.</returns>
    private static string Repeat(string sample)
    {
        var line = new StringBuilder(sample);
        while (line.Length < LineLength)
            line.Append(' ').Append(sample);

        return line.ToString();
    }
}
