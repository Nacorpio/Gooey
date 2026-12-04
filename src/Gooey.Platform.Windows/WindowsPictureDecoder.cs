using Gooey.Rendering;
using TerraFX.Interop.Windows;
using static TerraFX.Interop.Windows.Windows;

namespace Gooey.Platform.Windows;

/// <summary>The picture decoder of Windows, which reads every format the Windows Imaging Component has a codec for.</summary>
/// <remarks>
/// <para>
/// Every <see cref="Win32Platform"/> uses <see cref="Shared"/>. Windows brings codecs for PNG, JPEG, BMP, GIF, TIFF and
/// ICO, and further ones, such as WebP, may be installed. The decoder is thread-safe and works on any thread.
/// </para>
/// <para>
/// A file with several frames gives its first. Embedded color profiles and orientation tags are not applied.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var picture = await Task.Run(() => WindowsPictureDecoder.Shared.DecodeFile("photo.jpg"));
/// </code>
/// </example>
public sealed unsafe class WindowsPictureDecoder : IPictureDecoder
{
    /// <summary>The use of the multithreaded apartment that lets threads without an apartment of their own call COM, kept for the whole process.</summary>
    private static readonly Lazy<nint> _comUsage = new(UseCom);

    /// <summary>Creates the decoder.</summary>
    private WindowsPictureDecoder()
    {
    }

    /// <summary>Gets the decoder every <see cref="Win32Platform"/> uses.</summary>
    public static WindowsPictureDecoder Shared { get; } = new();

    /// <inheritdoc/>
    public Picture Decode(ReadOnlySpan<byte> encoded)
    {
        if (encoded.IsEmpty)
            throw new InvalidDataException("An empty file is not a picture.");

        _ = _comUsage.Value;

        IWICImagingFactory* factory = null;
        IWICStream* stream = null;
        IWICBitmapDecoder* decoder = null;
        IWICBitmapFrameDecode* frame = null;
        IWICFormatConverter* converter = null;
        try
        {
            var factoryClass = CLSID.CLSID_WICImagingFactory;
            ThrowIfFailed(CoCreateInstance(&factoryClass, null, (uint)CLSCTX.CLSCTX_INPROC_SERVER, __uuidof<IWICImagingFactory>(), (void**)&factory));

            fixed (byte* bytes = encoded)
            {
                ThrowIfFailed(factory->CreateStream(&stream));
                ThrowIfFailed(stream->InitializeFromMemory(bytes, (uint)encoded.Length));
                Verify(factory->CreateDecoderFromStream((IStream*)stream, null, WICDecodeOptions.WICDecodeMetadataCacheOnDemand, &decoder));
                Verify(decoder->GetFrame(0, &frame));

                uint width;
                uint height;
                Verify(frame->GetSize(&width, &height));
                if (width is 0 or > Picture.MaxDimension || height is 0 or > Picture.MaxDimension)
                    throw new InvalidDataException($"A picture of {width} by {height} pixels is not between 1 and {Picture.MaxDimension} pixels in each direction.");

                var format = GUID.GUID_WICPixelFormat32bppRGBA;
                ThrowIfFailed(factory->CreateFormatConverter(&converter));
                Verify(converter->Initialize((IWICBitmapSource*)frame, &format, WICBitmapDitherType.WICBitmapDitherTypeNone, null, 0.0,
                    WICBitmapPaletteType.WICBitmapPaletteTypeCustom));

                var pixels = GC.AllocateUninitializedArray<Rgba32>((int)(width * height));
                fixed (Rgba32* destination = pixels)
                    Verify(converter->CopyPixels(null, width * 4, width * height * 4, (byte*)destination));

                return new Picture(new PixelSize((int)width, (int)height), pixels);
            }
        }
        finally
        {
            Release((IUnknown*)converter);
            Release((IUnknown*)frame);
            Release((IUnknown*)decoder);
            Release((IUnknown*)stream);
            Release((IUnknown*)factory);
        }
    }

    /// <summary>Keeps the multithreaded apartment alive, so any thread may call COM without initializing it.</summary>
    /// <returns>The cookie of the use.</returns>
    private static nint UseCom()
    {
        CO_MTA_USAGE_COOKIE cookie;
        ThrowIfFailed(CoIncrementMTAUsage(&cookie));

        return (nint)cookie.Value;
    }

    /// <summary>Throws when a step that reads the file failed.</summary>
    /// <param name="result">The result of the step.</param>
    /// <exception cref="InvalidDataException">The step failed.</exception>
    private static void Verify(HRESULT result)
    {
        if (result.FAILED)
            throw new InvalidDataException($"The bytes are not a picture Windows can decode (0x{result.Value:X8}).");
    }

    /// <summary>Releases a COM object, if there is one.</summary>
    /// <param name="instance">The object, or <see langword="null"/>.</param>
    private static void Release(IUnknown* instance)
    {
        if (instance is not null)
            instance->Release();
    }
}
