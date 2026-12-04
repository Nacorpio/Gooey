using TerraFX.Interop.DirectX;

namespace Gooey.Rendering.D3D12;

/// <summary>What a surface holds of one picture that the Image quads of its frames name.</summary>
/// <param name="picture">The picture.</param>
internal sealed unsafe class PictureTexture(Picture picture)
{
    /// <summary>Gets the picture.</summary>
    public Picture Picture { get; } = picture;

    /// <summary>Gets or sets the texture, with room for every level, or <see langword="null"/> until an Image of the picture is first drawn.</summary>
    public ID3D12Resource* Texture { get; set; }

    /// <summary>Gets or sets the place of the texture's shader resource view in the descriptor heap, once there is a texture.</summary>
    public int Descriptor { get; set; }

    /// <summary>Gets or sets the version of the pixels the first level holds, or <c>0</c> before the first upload.</summary>
    public long Version { get; set; }

    /// <summary>Gets or sets the version of the pixels the smaller levels were made from, or <c>0</c> before they first were.</summary>
    public long SmallerLevelsVersion { get; set; }

    /// <summary>Gets or sets the number of the last frame whose draw list named the picture.</summary>
    public long LastFrame { get; set; }

    /// <summary>Gets or sets whether the frame being recorded has yet to bring the texture up to date. The default is <see langword="false"/>.</summary>
    public bool IsPending { get; set; }

    /// <summary>Gets or sets the Image quad of the frame being recorded with the newest pixels of the picture, while <see cref="IsPending"/>.</summary>
    public ImageQuad Newest { get; set; }

    /// <summary>Gets or sets whether the frame being recorded draws the picture scaled down, while <see cref="IsPending"/>.</summary>
    public bool NeedsSmallerLevels { get; set; }
}
