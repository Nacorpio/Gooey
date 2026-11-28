namespace Gooey.Commands;

/// <summary>The Command registry entry of a Command: what Key Bindings, menus, the Command Palette and Agents know about it.</summary>
/// <param name="Name">The stable name of the Command, such as <c>message.send</c>.</param>
/// <param name="Risk">How much harm the Command can do if run by mistake.</param>
public sealed record CommandDescriptor(string Name, CommandRisk Risk);
