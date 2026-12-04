namespace Gooey.Platform;

/// <summary>A font file on disk and the face within it, as the operating system's font list gives it.</summary>
/// <param name="Path">The full path of the file.</param>
/// <param name="FaceIndex">The index of the face within the file, which is <c>0</c> unless the file is a collection.</param>
public readonly record struct FontFile(string Path, int FaceIndex);
