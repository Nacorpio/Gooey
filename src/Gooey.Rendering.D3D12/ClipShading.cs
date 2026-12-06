using System.Text;

namespace Gooey.Rendering.D3D12;

/// <summary>What the quad, glyph and image shaders share to draw through a clip region: the shader function, and how a draw list entry names its region.</summary>
/// <remarks>
/// <para>
/// Each instance carries its clip region, the rectangle and corner radius, so a clipped draw costs one more distance
/// function per pixel and no extra draw call. The function works in the same pixel units as the rounded rectangle of a
/// quad, so a clip edge is antialiased as the edge of a quad is, and an entry with no clip gets a region too large to
/// reach.
/// </para>
/// </remarks>
internal static class ClipShading
{
    /// <summary>The region of an entry that is not clipped, which reaches further than any render target.</summary>
    public static readonly ClipRegion Unclipped = new(new Rect(-1e6f, -1e6f, 2e6f, 2e6f), 0f);

    /// <summary>The HLSL function that gives how much of a pixel a clip region lets through, from <c>0</c> to <c>1</c>.</summary>
    private const string Function = """
        float ClipCoverage(float2 pixel, float4 clipRect, float radius)
        {
            float2 halfSize = clipRect.zw * 0.5;
            float corner = min(radius, min(halfSize.x, halfSize.y));
            float2 q = abs(pixel - clipRect.xy - halfSize) - halfSize + corner;
            float distance = length(max(q, 0)) + min(max(q.x, q.y), 0) - corner;
            return saturate(0.5 - distance);
        }

        """;

    /// <summary>Gets the clip region an entry of a draw list is drawn through.</summary>
    /// <param name="clip">The number of the region, counted from <c>1</c>, or <c>0</c> for none.</param>
    /// <param name="clips">The regions of the frame.</param>
    /// <returns>The region, or <see cref="Unclipped"/>.</returns>
    public static ClipRegion Of(int clip, ReadOnlySpan<ClipRegion> clips) => clip == 0 ? Unclipped : clips[clip - 1];

    /// <summary>Gets the source of a shader that draws through a clip region.</summary>
    /// <param name="source">The HLSL of the shader, which may call <c>ClipCoverage</c>.</param>
    /// <returns>The source, as UTF-8.</returns>
    public static byte[] Source(string source) => Encoding.UTF8.GetBytes(Function + source);
}
