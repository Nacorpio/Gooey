namespace Gooey.Commands;

/// <summary>How much harm a Command can do if run by mistake.</summary>
/// <remarks>
/// <para>The Command Risk decides whether an Agent needs the user's confirmation to run a Command: anything above <see cref="Safe"/> does.</para>
/// <para>It has no default. The source generator reports an error for a Command that does not declare one, so the level is always a visible decision of the Command's author.</para>
/// </remarks>
public enum CommandRisk
{
    /// <summary>The Command only reads, or changes nothing the user would mind, such as moving focus.</summary>
    Safe = 1,

    /// <summary>The Command changes the user's data, and the change can be undone.</summary>
    Reversible = 2,

    /// <summary>The Command changes the user's data or reaches outside the app, and the change cannot be undone.</summary>
    Destructive = 3,
}
