using Gooey.Components;
using Gooey.Input;

namespace Gooey.Scenarios;

/// <summary>A dense screen of Buttons that the pointer sweeps over, each move followed by the frame it changes (ADR-0012).</summary>
/// <remarks>
/// <para>
/// The window holds 540 Buttons of the Gooey Theme in 18 columns and 30 rows, which fill it, in the four Style Variants, with an icon
/// Slot on every fourth. Each pointer move enters the next Button, so each frame changes the face and the label of two
/// Buttons: the one the pointer left and the one it entered. The Scenario judges the frame time of that frame, and that the
/// UI thread and the render thread together allocate nothing once the Buttons are mounted.
/// </para>
/// <para>
/// The Scenario sends events through the delegates it is given, so it runs in a window that renders on a GPU and in one
/// that records what it would draw.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(ButtonScenario.WindowSize, ButtonScenario.CreateEnvironment());
/// var scenario = new ButtonScenario(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);
/// scenario.HoverNext();
/// </code>
/// </example>
public sealed class ButtonScenario
{
    /// <summary>The number of columns of Buttons.</summary>
    private const int Columns = 18;

    /// <summary>The number of rows of Buttons.</summary>
    private const int Rows = 30;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The Style Variants the Buttons take turns in.</summary>
    private static readonly StyleVariant[] _variants = [ButtonVariants.Primary, ButtonVariants.Secondary, ButtonVariants.Ghost, ButtonVariants.Danger];

    /// <summary>Gives the window an Input Event, as the platform does.</summary>
    private readonly Action<InputEvent> _send;

    /// <summary>Runs the requested frame and waits until it is presented.</summary>
    private readonly Action _renderFrames;

    /// <summary>The places the pointer visits, the middle of each Button in turn.</summary>
    private readonly Point[] _places = new Point[Columns * Rows];

    /// <summary>The number of moves sent.</summary>
    private int _moves;

    /// <summary>Creates a Scenario that has mounted its Buttons in a window and sent no input.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>, opened with <see cref="CreateEnvironment"/>.</param>
    /// <param name="send">Gives the window an Input Event, as the platform does.</param>
    /// <param name="renderFrames">Runs the requested frame and waits until it is presented.</param>
    public ButtonScenario(Window window, Action<InputEvent> send, Action renderFrames)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(send);
        ArgumentNullException.ThrowIfNull(renderFrames);

        _send = send;
        _renderFrames = renderFrames;

        for (var i = 0; i < _places.Length; i++)
        {
            var props = new ButtonProps($"Action {i:D4}")
            {
                Variant = _variants[i % _variants.Length],
                Icon = i % 4 == 0 ? static slot => slot.AddBox(new Rect(0f, 0f, 12f, 12f), new Color(0.5f, 0.5f, 0.5f), cornerRadius: 2f) : null,
            };
            var button = window.Mount(Button.Create, props);
            button.Position = new Point(8f + (i % Columns * 104f), 8f + (i / Columns * 34f));
            _places[i] = new Point(button.Position.X + 24f, button.Position.Y + 16f);
        }

        _renderFrames();
    }

    /// <summary>Creates the Environment the window is opened with: the Gooey Theme.</summary>
    /// <param name="fontFamily">The font family to set the Buttons in, or <see langword="null"/> for the Theme's, which is Segoe UI.</param>
    /// <returns>The Environment.</returns>
    public static EnvironmentValues CreateEnvironment(string? fontFamily = null) =>
        EnvironmentValues.Empty.WithTheme(fontFamily is null ? GooeyTheme.Theme : GooeyTheme.Theme.Derive().With(GooeyTokens.FontBody, new Font(fontFamily, 13f)));

    /// <summary>Moves the pointer onto the next Button and runs the frame it changes.</summary>
    /// <returns>Whether a frame was presented.</returns>
    public bool HoverNext()
    {
        var place = _places[_moves++ % _places.Length];
        _send(new InputEvent(new PointerInput(PointerEventKind.Move, place, PointerDevice.Mouse, 0, PointerButtons.None, PointerButtons.None, Gooey.Commands.KeyModifiers.None, System.Diagnostics.Stopwatch.GetTimestamp())));
        _renderFrames();

        return true;
    }
}
