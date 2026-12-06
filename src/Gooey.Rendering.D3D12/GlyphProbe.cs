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
