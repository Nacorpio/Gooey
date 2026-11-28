using Gooey.Commands;

namespace Gooey.Smoke;

/// <summary>The NativeAOT smoke app, which CI publishes and runs to prove the packages stay trim- and AOT-clean.</summary>
public static class Program
{
    /// <summary>Runs the smoke app.</summary>
    /// <returns><c>0</c> when the app ran to a clean exit, <c>1</c> when invoking a Command by name did not run its handler.</returns>
    public static int Main()
    {
        var registry = new CommandRegistry();
        string? greeted = null;
        registry.Register<Greet>(command => greeted = command.Name);

        registry.Invoke("smoke.greet", new(new Dictionary<string, object?> { ["Name"] = "NativeAOT" }));

        if (greeted != "NativeAOT")
        {
            Console.WriteLine("Invoking the smoke.greet Command did not run its handler.");
            return 1;
        }

        Console.WriteLine("Gooey smoke app ran to a clean exit.");

        return 0;
    }
}

/// <summary>Greets someone, so the smoke app can invoke a Command by name.</summary>
/// <param name="Name">The name to greet.</param>
[Command("smoke.greet", Risk = CommandRisk.Safe)]
public sealed partial record Greet(string Name);
