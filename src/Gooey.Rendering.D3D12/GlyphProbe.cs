using System.Collections.Concurrent;

namespace Gooey.Rendering.D3D12;

/// <summary>Probe.</summary>
public static class GlyphProbe
{
    /// <summary>Probe.</summary>
    public static readonly ConcurrentQueue<string> Log = new();

    /// <summary>Probe.</summary>
    public static readonly ConcurrentDictionary<string, (long Hash, int Count)> Seen = new();

    /// <summary>Probe.</summary>
    public static long Total;

    /// <summary>Probe.</summary>
    public static long Immediate;

    /// <summary>Probe.</summary>
    public static long CrossTime;

    /// <summary>Probe.</summary>
    public static readonly ConcurrentDictionary<string, int> Experiments = new();

    /// <summary>Probe.</summary>
    public static readonly ConcurrentDictionary<string, KeyState> States = new();

    /// <summary>Probe.</summary>
    public sealed class KeyState
    {
        /// <summary>Probe.</summary>
        public readonly List<(long Hash, byte[] Data, int Width)> Variants = [];

        /// <summary>Probe.</summary>
        public readonly List<string> Sequence = [];
    }

    /// <summary>Probe.</summary>
    /// <param name="name">Probe.</param>
    /// <param name="hash">Probe.</param>
    /// <param name="data">Probe.</param>
    /// <param name="width">Probe.</param>
    /// <param name="who">Probe.</param>
    public static void Record(string name, long hash, byte[] data, int width, string who)
    {
        var state = States.GetOrAdd(name, static _ => new KeyState());
        lock (state)
        {
            var index = state.Variants.FindIndex(v => v.Hash == hash);
            if (index < 0)
            {
                state.Variants.Add((hash, data, width));
                index = state.Variants.Count - 1;
                if (index > 0)
                {
                    var first = state.Variants[0].Data;
                    var n = 0;
                    var shown = "";
                    for (var i = 0; i < data.Length && i < first.Length; i++)
                    {
                        if (data[i] != first[i])
                        {
                            n++;
                            if (n <= 4)
                                shown += $" ({i % width},{i / width}: v0={first[i]:x2} v{index}={data[i]:x2})";
                        }
                    }

                    Log.Enqueue($"VARIANT {name} #{index} by {who}: {n} bytes differ from #0;{shown}");
                }
            }

            state.Sequence.Add($"{index}@{who}");
        }
    }

    /// <summary>Probe.</summary>
    /// <returns>Probe.</returns>
    public static string Sequences()
    {
        var lines = new List<string>();
        foreach (var (name, state) in States)
        {
            lock (state)
            {
                if (state.Variants.Count > 1 && lines.Count < 6)
                    lines.Add($"SEQ {name}: {string.Join(" ", state.Sequence)}");
            }
        }

        lines.Add("EXP " + string.Join(" ", Experiments.OrderBy(static e => e.Key).Select(static e => $"{e.Key}={e.Value}")));

        return string.Join("\n", lines);
    }

    /// <summary>Probe.</summary>
    /// <param name="bytes">Probe.</param>
    /// <returns>Probe.</returns>
    public static long Hash(ReadOnlySpan<byte> bytes)
    {
        var h = 1469598103934665603L;
        foreach (var b in bytes)
            h = (h ^ b) * 1099511628211L;

        return h;
    }
}
