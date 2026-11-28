namespace Gooey.Commands;

/// <summary>The Command registry entry of a Command: what Key Bindings, menus, the Command Palette and Agents know about it.</summary>
/// <remarks>
/// <para>An Agent calls a Command as a tool: <see cref="Name"/> is the tool name, <see cref="Description"/> the tool description, and <see cref="ParameterSchema"/> the input schema (ADR-0010).</para>
/// <para>The source generator fills all of them from the Command record and its XML documentation.</para>
/// </remarks>
/// <param name="Name">The stable name of the Command, such as <c>message.send</c>.</param>
/// <param name="Risk">How much harm the Command can do if run by mistake.</param>
/// <param name="Description">What the Command does, taken from the record's XML summary, as plain text.</param>
/// <param name="ParameterSchema">The JSON schema of the Command's parameters, as JSON text: an object schema with one property per parameter.</param>
public sealed record CommandDescriptor(string Name, CommandRisk Risk, string Description = "", string ParameterSchema = CommandDescriptor.NoParameters)
{
    /// <summary>The JSON schema of a Command without parameters.</summary>
    public const string NoParameters = """{"type":"object","properties":{},"additionalProperties":false}""";
}
