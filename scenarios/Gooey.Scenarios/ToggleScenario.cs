using Gooey.Components;
using Gooey.Input;

namespace Gooey.Scenarios;

/// <summary>A dense screen of Checkboxes, Switches and Toggle Buttons that the pointer clicks one after the other, each click followed by the frame it changes (ADR-0012).</summary>
/// <remarks>
/// <para>
/// The window holds 1,080 toggles of the Gooey Theme in 12 columns and 90 rows, in turns a Checkbox, a Switch and a Toggle
/// Button. Each step moves the pointer onto the next one and clicks it, so one frame changes the hover of two toggles, shows
/// the one that was clicked pressed and then switched, and moves a Switch's thumb. The Scenario judges the frame time of that
/// frame, and that the UI thread and the render thread together allocate nothing once the toggles are mounted and have been
/// switched once.
/// </para>
/// <para>
/// The Scenario sends events through the delegates it is given, so it runs in a window that renders on a GPU and in one
/// that records what it would draw.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(ToggleScenario.WindowSize, ToggleScenario.CreateEnvironment());
/// var scenario = new ToggleScenario(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);
/// scenario.ClickNext();
/// </code>
/// </example>
public sealed class ToggleScenario
{
    /// <summary>The number of columns of toggles.</summary>
    private const int Columns = 12;

    /// <summary>The number of rows of toggles.</summary>
    private const int Rows = 30;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>Gives the window an Input Event, as the platform does.</summary>
    private readonly Action<InputEvent> _send;

    /// <summary>Runs the requested frame and waits until it is presented.</summary>
    private readonly Action _renderFrames;

    /// <summary>The places the pointer visits, the middle of each toggle in turn.</summary>
    private readonly Point[] _places = new Point[Columns * Rows];

    /// <summary>The number of clicks sent.</summary>
    private int _clicks;

    /// <summary>Creates a Scenario that has mounted its toggles in a window and sent no input.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>, opened with <see cref="CreateEnvironment"/>.</param>
    /// <param name="send">Gives the window an Input Event, as the platform does.</param>
    /// <param name="renderFrames">Runs the requested frame and waits until it is presented.</param>
    public ToggleScenario(Window window, Action<InputEvent> send, Action renderFrames)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(send);
        ArgumentNullException.ThrowIfNull(renderFrames);

        _send = send;
        _renderFrames = renderFrames;

        for (var i = 0; i < _places.Length; i++)
        {
            var isChecked = new Signal<bool>(i % 5 == 0);
            var label = $"Option {i:D4}";
            var toggle = (i % 3) switch
            {
                0 => window.Mount(Checkbox.Create, new CheckboxProps(label, isChecked)),
                1 => window.Mount(Switch.Create, new SwitchProps(label, isChecked)),
                _ => window.Mount(ToggleButton.Create, new ToggleButtonProps(label, isChecked)),
            };
            toggle.Position = new Point(8f + (i % Columns * 158f), 8f + (i / Columns * 34f));
            _places[i] = new Point(toggle.Position.X + 14f, toggle.Position.Y + 14f);
        }

        _renderFrames();
    }

    /// <summary>Creates the Environment the window is opened with: the Gooey Theme.</summary>
    /// <param name="fontFamily">The font family to set the text and the icons in, or <see langword="null"/> for the Theme's own, which are Segoe UI and Lucide.</param>
    /// <returns>The Environment.</returns>
    public static EnvironmentValues CreateEnvironment(string? fontFamily = null) =>
        EnvironmentValues.Empty.WithTheme(fontFamily is null ? GooeyTheme.Theme : GooeyTheme.Theme.Derive().With(GooeyTokens.FontBody, new Font(fontFamily, 13f)).With(GooeyTokens.FontIcon, new Font(fontFamily, 16f)));

    /// <summary>Moves the pointer onto the next toggle, clicks it, and runs the frame it changes.</summary>
    public void ClickNext()
    {
        var place = _places[_clicks++ % _places.Length];
        _send(DenseRun.Pointer(PointerEventKind.Move, place, PointerButtons.None, PointerButtons.None));
        _send(DenseRun.Pointer(PointerEventKind.Press, place, PointerButtons.Primary, PointerButtons.Primary));
        _send(DenseRun.Pointer(PointerEventKind.Release, place, PointerButtons.None, PointerButtons.Primary));
        _renderFrames();
    }
}
