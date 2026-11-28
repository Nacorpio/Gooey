namespace Gooey.Commands;

/// <summary>Marks a partial record as a Command, which the source generator turns into a Command registry entry.</summary>
/// <remarks>
/// <para>The record's primary constructor parameters are the Command's arguments, and its XML documentation is part of its contract (ADR-0010).</para>
/// <para>The record's XML summary becomes the Command's description, and each <c>param</c> becomes the description of that parameter in the Command's JSON schema.</para>
/// <para>The build fails when <see cref="Risk"/> is not set, when two Commands share a name, when the record is not a top-level, non-generic partial record, or when it has no XML summary.</para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// /// &lt;summary&gt;Sends the draft in the composer to the current conversation.&lt;/summary&gt;
/// [Command("message.send", Risk = CommandRisk.Destructive)]
/// public sealed partial record SendMessage(string? Text = null);
/// </code>
/// </example>
/// <param name="name">The stable name of the Command, such as <c>message.send</c>.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class CommandAttribute(string name) : Attribute
{
    /// <summary>Gets the stable name of the Command, which Key Bindings and Agents use to invoke it.</summary>
    public string Name { get; } = name;

    /// <summary>Gets or sets how much harm the Command can do if run by mistake. It must be set.</summary>
    public CommandRisk Risk { get; set; }
}
