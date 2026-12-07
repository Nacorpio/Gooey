using System.Diagnostics;

namespace Gooey;

/// <summary>Where problems with Styles are reported, such as a Style Variant that a Part does not declare.</summary>
/// <remarks>
/// <para>
/// A problem never stops the app: Gooey carries on with the default look and reports once. With no subscriber to
/// <see cref="Reported"/>, a report goes to the standard error stream and to the debugger.
/// </para>
/// </remarks>
public static class StyleDiagnostics
{
    /// <summary>Occurs when a problem with a Style is found. A subscriber replaces the default output.</summary>
    public static event Action<string>? Reported;

    /// <summary>Reports a problem.</summary>
    /// <param name="message">The message, which names what is wrong.</param>
    internal static void Report(string message)
    {
        if (Reported is { } reported)
        {
            reported(message);
            return;
        }

        var text = $"Style: {message}";
        Console.Error.WriteLine(text);
        Debugger.Log(0, "Gooey", text + Environment.NewLine);
    }
}
