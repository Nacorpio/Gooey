namespace Gooey.Ai;

/// <summary>The kinds of content a model reads or writes.</summary>
[Flags]
public enum AiModalities
{
    /// <summary>The provider did not say.</summary>
    None = 0,

    /// <summary>Text.</summary>
    Text = 1,

    /// <summary>Images.</summary>
    Image = 1 << 1,

    /// <summary>Audio.</summary>
    Audio = 1 << 2,

    /// <summary>Video.</summary>
    Video = 1 << 3,

    /// <summary>Files, such as PDF documents.</summary>
    File = 1 << 4,
}
