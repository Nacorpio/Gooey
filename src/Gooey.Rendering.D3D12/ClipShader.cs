using System.Text;

namespace Gooey.Rendering.D3D12;

/// <summary>The shader code that clips a pixel to the <see cref="ClipRegion"/> an entry of the draw list names, shared by every renderer of the draw list.</summary>
/// <remarks>
/// <para>
/// The clips of a frame are one buffer, bound as a root descriptor at <see cref="Register"/>. A pixel inside the rectangle and the rounded
/// rectangle of its clip keeps its coverage, one outside loses it, and the edges blend over a pixel as the edges of a quad do.
/// </para>
/// </remarks>
internal static class ClipShader
{
    /// <summary>The shader register of the buffer of clips, <c>t</c> followed by this.</summary>
    public const int Register = 8;

    /// <summary>The size of one clip in the buffer, in bytes.</summary>
    public const int Stride = 36;

    /// <summary>The HLSL that declares the buffer and <c>ClipCoverage</c>.</summary>
    private const string Hlsl = """
        ByteAddressBuffer Clips : register(t8);
        float ClipCoverage(uint index, float2 pixel)
        {
            if (index == 0)
                return 1;

            uint offset = index * 36;
            float4 bounds = asfloat(Clips.Load4(offset));
            float4 corner = asfloat(Clips.Load4(offset + 16));
            float radius = asfloat(Clips.Load(offset + 32));
            float2 inside = min(pixel - bounds.xy, bounds.xy + bounds.zw - pixel);
            float rectangle = saturate(0.5 + min(inside.x, inside.y));
            float2 halfSize = corner.zw * 0.5;
            float r = min(radius, min(halfSize.x, halfSize.y));
            float2 q = abs(pixel - (corner.xy + halfSize)) - halfSize + r;
            float distance = length(max(q, 0)) + min(max(q.x, q.y), 0) - r;

            return rectangle * saturate(0.5 - distance);
        }

        """;

    /// <summary>The HLSL of a pixel shader that does not clip, which is what a frame without clips draws with, so that costs it nothing.</summary>
    private const string None = """
        float ClipCoverage(uint index, float2 pixel) { return 1; }

        """;

    /// <summary>Puts no clip code before the code of a shader, which makes its <c>ClipCoverage</c> always <c>1</c>.</summary>
    /// <param name="source">The HLSL of the shader.</param>
    /// <returns>The source, as UTF-8.</returns>
    public static byte[] Without(string source) => Encoding.UTF8.GetBytes(None + source);

    /// <summary>Puts the clip code before the code of a shader.</summary>
    /// <param name="source">The HLSL of the shader.</param>
    /// <returns>The source, as UTF-8.</returns>
    public static byte[] With(string source) => Encoding.UTF8.GetBytes(Hlsl + source);
}
