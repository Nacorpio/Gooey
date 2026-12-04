namespace Gooey.Platform;

/// <summary>A decoder of encoded picture files, such as PNG and JPEG, into the pictures that Images show.</summary>
/// <remarks>
/// <para>
/// Each platform package implements this interface with the decoders of its operating system, reached through
/// <see cref="IPlatform.PictureDecoder"/>. Every window provides it in its Environment, as
/// <see cref="IPictureDecoder"/>. An app replaces it through its platform, or through the Environment of a window or a
/// subtree, for example to support a format of its own.
/// </para>
/// <para>
/// Decoding takes time that grows with the picture, so decode large pictures on a background thread: an implementation
/// must be thread-safe.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// static Element Photo(ComponentSetup setup, string path)
/// {
///     var picture = setup.Environment.Get&lt;IPictureDecoder&gt;().DecodeFile(path);
///
///     return setup.AddImage(new Rect(0f, 0f, picture.Size.Width, picture.Size.Height), picture);
/// }
/// </code>
/// </example>
public interface IPictureDecoder
{
    /// <summary>Decodes the bytes of an encoded picture file. A file with several frames gives its first.</summary>
    /// <param name="encoded">The whole file.</param>
    /// <returns>A new picture.</returns>
    /// <exception cref="InvalidDataException">
    /// The bytes are not a picture of a format the decoder knows, are damaged, or hold a picture larger than
    /// <see cref="Picture.MaxDimension"/> in either direction.
    /// </exception>
    public Picture Decode(ReadOnlySpan<byte> encoded);

    /// <summary>Reads and decodes an encoded picture file.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>A new picture.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty.</exception>
    /// <exception cref="IOException">The file cannot be read.</exception>
    /// <exception cref="InvalidDataException">The file is not a picture the decoder can read, as for <see cref="Decode"/>.</exception>
    public Picture DecodeFile(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        return Decode(File.ReadAllBytes(path));
    }
}
