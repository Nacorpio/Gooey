namespace Gooey.Ai;

/// <summary>Who wrote a message of a chat.</summary>
public enum AiChatRole
{
    /// <summary>The message sets the rules and the tone for the model.</summary>
    System,

    /// <summary>The message comes from the person who talks to the model.</summary>
    User,

    /// <summary>The message is an earlier reply of the model.</summary>
    Assistant,
}
