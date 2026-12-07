namespace Gooey.Ai;

/// <summary>One text message of a chat.</summary>
/// <param name="Role">Who wrote the message.</param>
/// <param name="Text">The text of the message.</param>
public sealed record AiChatMessage(AiChatRole Role, string Text)
{
    /// <summary>Creates a message from the system.</summary>
    /// <param name="text">The text of the message.</param>
    /// <returns>The message.</returns>
    public static AiChatMessage System(string text) => new(AiChatRole.System, text);

    /// <summary>Creates a message from the user.</summary>
    /// <param name="text">The text of the message.</param>
    /// <returns>The message.</returns>
    public static AiChatMessage User(string text) => new(AiChatRole.User, text);

    /// <summary>Creates a message from the assistant.</summary>
    /// <param name="text">The text of the message.</param>
    /// <returns>The message.</returns>
    public static AiChatMessage Assistant(string text) => new(AiChatRole.Assistant, text);
}
