using System.Diagnostics;
using System.Text;

namespace ChatListSpike;

/// <summary>PROTOTYPE. Records frame times and allocations into preallocated arrays, so recording allocates nothing.</summary>
public sealed class FrameRecorder(int capacity)
{
    private readonly double[] _frameMs = new double[capacity];
    private readonly long[] _bytes = new long[capacity];
    private readonly double[] _renderMs = new double[capacity];
    private readonly double[] _gpuMs = new double[capacity];
    private readonly int[] _gcStart = new int[3];
    private int _count;
    private long _startTimestamp;
    private long _lastTimestamp;
    private long _startBytes;
    private long _lastBytes;

    /// <summary>Starts measuring at the start of a frame.</summary>
    public void Start()
    {
        for (var generation = 0; generation < 3; generation++)
            _gcStart[generation] = GC.CollectionCount(generation);

        _startBytes = _lastBytes = GC.GetAllocatedBytesForCurrentThread();
        _startTimestamp = _lastTimestamp = Stopwatch.GetTimestamp();
    }

    /// <summary>Ends the previous frame and starts the next one.</summary>
    public void Mark()
    {
        var timestamp = Stopwatch.GetTimestamp();
        var bytes = GC.GetAllocatedBytesForCurrentThread();

        if (_count < _frameMs.Length)
        {
            _frameMs[_count] = (timestamp - _lastTimestamp) * 1000.0 / Stopwatch.Frequency;
            _bytes[_count] = bytes - _lastBytes;
            _count++;
        }

        _lastTimestamp = timestamp;
        _lastBytes = bytes;
    }

    /// <summary>Records how long the current frame spent in the variant's own code, between two timestamps.</summary>
    public void RecordRender(long start, long end)
    {
        if (_count < _renderMs.Length)
            _renderMs[_count] = (end - start) * 1000.0 / Stopwatch.Frequency;
    }

    /// <summary>Records the GPU time of a recent frame, in milliseconds; 0 means unknown.</summary>
    public void RecordGpu(double milliseconds)
    {
        if (_count < _gpuMs.Length)
            _gpuMs[_count] = milliseconds;
    }

    /// <summary>Builds the text report. Allocates, so call it only after measuring.</summary>
    public string Report(string variant, double startupMs, double speed, double warmup, string details, double refreshMs)
    {
        var gc = new int[3];
        for (var generation = 0; generation < 3; generation++)
            gc[generation] = GC.CollectionCount(generation) - _gcStart[generation];

        var totalBytes = _lastBytes - _startBytes;
        var seconds = (_lastTimestamp - _startTimestamp) / (double)Stopwatch.Frequency;
        var sorted = _frameMs.AsSpan(0, _count).ToArray();
        Array.Sort(sorted);
        var render = _renderMs.AsSpan(0, _count).ToArray();
        Array.Sort(render);
        var framesWithAllocations = 0;
        long maxBytes = 0;
        for (var i = 0; i < _count; i++)
        {
            if (_bytes[i] > 0)
                framesWithAllocations++;
            maxBytes = Math.Max(maxBytes, _bytes[i]);
        }

        var memory = GC.GetGCMemoryInfo();
        var text = new StringBuilder();
        text.AppendLine($"variant: {variant}");
        text.AppendLine($"runtime: {System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription}, NativeAOT: {string.IsNullOrEmpty(typeof(object).Assembly.Location)}");
        text.AppendLine($"details: {details}");
        text.AppendLine($"scroll speed: {speed} px/s, warm-up {warmup} s (not measured), measured {seconds:F1} s");
        text.AppendLine($"startup to first frame: {startupMs:F1} ms");
        text.AppendLine($"frames: {_count}, mean {seconds * 1000 / Math.Max(1, _count):F3} ms ({_count / seconds:F0} fps)");
        text.AppendLine($"frame time p50 {Percentile(sorted, 0.50):F3} ms, p95 {Percentile(sorted, 0.95):F3} ms, p99 {Percentile(sorted, 0.99):F3} ms, max {sorted[^1]:F3} ms");
        var hitchLimit = 1.5 * Percentile(sorted, 0.50);
        var hitches = 0;
        foreach (var frame in sorted)
        {
            if (frame > hitchLimit)
                hitches++;
        }

        text.AppendLine($"hitches (frames over 1.5 x p50 = {hitchLimit:F2} ms): {hitches} ({100.0 * hitches / Math.Max(1, _count):F2} %)");
        if (refreshMs > 0)
        {
            var missedFrames = 0;
            var missedRefreshes = 0L;
            for (var i = 0; i < _count; i++)
            {
                if (_frameMs[i] > 1.5 * refreshMs)
                {
                    missedFrames++;
                    missedRefreshes += (long)Math.Round(_frameMs[i] / refreshMs) - 1;
                }
            }

            text.AppendLine($"paced: refresh interval {refreshMs:F3} ms ({1000 / refreshMs:F1} Hz); missed frames (over 1.5 x refresh) {missedFrames} ({100.0 * missedFrames / Math.Max(1, _count):F3} %), refreshes missed in total {missedRefreshes}");
        }

        var gpu = _gpuMs.AsSpan(0, _count).ToArray().Where(static value => value > 0).ToArray();
        Array.Sort(gpu);
        if (gpu.Length > 0)
            text.AppendLine($"GPU time p50 {Percentile(gpu, 0.50):F3} ms, p95 {Percentile(gpu, 0.95):F3} ms, p99 {Percentile(gpu, 0.99):F3} ms, max {gpu[^1]:F3} ms ({gpu.Length} frames with timestamps)");

        text.AppendLine($"render work (variant code only, no present) p50 {Percentile(render, 0.50):F3} ms, p95 {Percentile(render, 0.95):F3} ms, p99 {Percentile(render, 0.99):F3} ms, max {render[^1]:F3} ms");
        text.AppendLine($"allocated: {totalBytes} bytes total, {(double)totalBytes / Math.Max(1, _count):F1} bytes per frame, max {maxBytes} bytes in one frame, {framesWithAllocations} frames allocated");
        text.AppendLine($"GC collections during measurement: gen0 {gc[0]}, gen1 {gc[1]}, gen2 {gc[2]}");
        text.AppendLine($"GC heap after run: {memory.HeapSizeBytes / 1048576.0:F1} MiB, working set {Environment.WorkingSet / 1048576.0:F1} MiB");
        return text.ToString();
    }

    private static double Percentile(double[] sorted, double fraction) =>
        sorted[Math.Clamp((int)Math.Ceiling(fraction * sorted.Length) - 1, 0, sorted.Length - 1)];
}
