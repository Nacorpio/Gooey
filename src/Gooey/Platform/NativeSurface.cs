namespace Gooey.Platform;

/// <summary>The operating system object a GPU backend presents into, as a platform hands it over.</summary>
/// <param name="Kind">What <paramref name="Handle"/> is.</param>
/// <param name="Handle">The native handle, such as a Win32 <c>HWND</c>.</param>
public readonly record struct NativeSurface(NativeSurfaceKind Kind, nint Handle);

/// <summary>The kinds of native objects a <see cref="NativeSurface"/> can hold.</summary>
public enum NativeSurfaceKind
{
    /// <summary>No native object, as for a headless window; a GPU backend renders such a surface offscreen.</summary>
    None,

    /// <summary>A Win32 window handle (<c>HWND</c>).</summary>
    Win32Window,
}
