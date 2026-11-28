namespace Gooey;

/// <summary>How a new window looks when it opens.</summary>
/// <param name="Title">The title the operating system shows for the window.</param>
/// <param name="Size">The size of the client area, in physical pixels.</param>
public sealed record WindowOptions(string Title, PixelSize Size);
