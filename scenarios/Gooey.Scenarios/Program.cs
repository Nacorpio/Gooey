using System.Globalization;
using Gooey.Scenarios;
using Gooey.Testing;

if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19045))
{
    Console.Error.WriteLine("The Scenarios need Windows 10 22H2 or later.");

    return 1;
}

if (args.Contains("--styles"))
    return StyleRun.Run(!args.Contains("--hardware"));

if (args.Contains("--button"))
    return ButtonRun.Run(!args.Contains("--hardware"));

if (args.Contains("--icon-button"))
{
    return DenseRun.Run(!args.Contains("--hardware"), IconButtonScenario.WindowSize, IconButtonScenario.CreateEnvironment(), static (window, send, render) =>
    {
        var scenario = new IconButtonScenario(window, send, render);

        return scenario.HoverNext;
    }, "an Icon Button");
}

if (args.Contains("--toggle"))
{
    return DenseRun.Run(!args.Contains("--hardware"), ToggleScenario.WindowSize, ToggleScenario.CreateEnvironment(), static (window, send, render) =>
    {
        var scenario = new ToggleScenario(window, send, render);

        return scenario.ClickNext;
    }, "a Checkbox, a Switch or a Toggle Button");
}

if (args.Contains("--input-latency"))
    return InputLatencyRun.Run(!args.Contains("--hardware"));

if (args.Contains("--chat-scroll"))
    return ChatListScrollRun.Run(!args.Contains("--hardware"));

if (args.Contains("--glyph-churn"))
    return GlyphChurnRun.Run(!args.Contains("--hardware"));

// The first two seconds rasterize the glyphs and grow the buffers, so only the ten seconds after them are measured.
const int WarmUpTicks = 2 * TokenStreamScenario.TicksPerSecond;
const int MeasuredTicks = 10 * TokenStreamScenario.TicksPerSecond;
const int ExpectedTokens = 10 * TokenStreamScenario.TokensPerSecond;

var useWarp = !args.Contains("--hardware");
using var headless = new HeadlessWindow(new Gooey.Rendering.D3D12.Direct3D12Backend { UseWarp = useWarp }, TokenStreamScenario.WindowSize);
using var scenario = new TokenStreamScenario(headless, (WarmUpTicks + MeasuredTicks) * TokenStreamScenario.TokensPerSecond / TokenStreamScenario.TicksPerSecond);

for (var i = 0; i < WarmUpTicks; i++)
    scenario.Tick();

var ticks = new TokenStreamTick[MeasuredTicks];
for (var i = 0; i < ticks.Length; i++)
    ticks[i] = scenario.Tick();

var withTokens = ticks.Where(static tick => tick.NewTokens > 0).ToArray();
var without = ticks.Where(static tick => tick.NewTokens == 0).ToArray();
var times = ticks.Where(static tick => tick.IsPresented).Select(static tick => tick.FrameTime.TotalMilliseconds).Order().ToArray();

Print($"Adapter: {(useWarp ? "WARP" : "hardware")}");
Print($"Tokens written: {withTokens.Sum(static tick => tick.NewTokens)}");
Print($"Frames presented: {times.Length}, {withTokens.Length} of them with a new token");
Print($"Median frame time (ms): {Percentile(times, 0.5):F3}");
Print($"Slowest frame time (ms): {times[^1]:F3}");
Print($"99th percentile frame time (ms): {Percentile(times, 0.99):F3}");
Print($"Bytes allocated by ticks without a new token: {without.Sum(static tick => tick.AllocatedBytes)}");
Print($"Bytes allocated by frames with a new token: {withTokens.Sum(static tick => tick.AllocatedBytes)}");
Print($"Most bytes allocated by one frame with a new token: {withTokens.Max(static tick => tick.AllocatedBytes)}");

var failures = new List<string>();
if (withTokens.Sum(static tick => tick.NewTokens) != ExpectedTokens || withTokens.Any(static tick => !tick.IsPresented))
    failures.Add($"The stream did not write {ExpectedTokens} tokens and present each of them.");

if (withTokens.Any(static tick => tick.ShapedTextElements != 1) || without.Any(static tick => tick.ShapedTextElements != 0))
    failures.Add("A frame shaped something other than the streaming Text.");

if (without.Sum(static tick => tick.AllocatedBytes) != 0)
    failures.Add("A tick without a new token allocated.");

foreach (var failure in failures)
    Console.Error.WriteLine(failure);

return failures.Count == 0 ? 0 : 1;

static void Print(FormattableString line) => Console.WriteLine(line.ToString(CultureInfo.InvariantCulture));

static double Percentile(double[] sorted, double fraction) => sorted[(int)Math.Ceiling(sorted.Length * fraction) - 1];
