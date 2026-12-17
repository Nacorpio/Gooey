using Gooey.Components;
using Gooey.Input;

namespace Gooey.Scenarios;

/// <summary>A dense screen of Icon Buttons that the pointer sweeps over, each move followed by the frame it changes (ADR-0012).</summary>
/// <remarks>
/// <para>
/// The window holds 1,080 Icon Buttons of the Gooey Theme in 36 columns and 30 rows, which fill it, in the four Style
/// Variants. Each pointer move enters the next one, so each frame changes the face and the icon of two Icon Buttons: the one
/// the pointer left and the one it entered. The Scenario judges the frame time of that frame, and that the UI thread and the
/// render thread together allocate nothing once the Icon Buttons are mounted.
/// </para>
/// <para>
/// The Scenario sends events through the delegates it is given, so it runs in a window that renders on a GPU and in one
/// that records what it would draw.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// using var headless = HeadlessWindow.OpenOnWarp(IconButtonScenario.WindowSize, IconButtonScenario.CreateEnvironment());
/// var scenario = new IconButtonScenario(headless.Window, input => headless.Platform.SendInput(input), headless.RenderFrames);
/// scenario.HoverNext();
/// </code>
/// </example>
public sealed class IconButtonScenario
{
    /// <summary>The number of columns of Icon Buttons.</summary>
    private const int Columns = 36;

    /// <summary>The number of rows of Icon Buttons.</summary>
    private const int Rows = 30;

    /// <summary>The client size of the window.</summary>
    public static readonly PixelSize WindowSize = new(1920, 1080);

    /// <summary>The Style Variants the Icon Buttons take turns in.</summary>
    private static readonly StyleVariant[] _variants = [ButtonVariants.Ghost, ButtonVariants.Secondary, ButtonVariants.Primary, ButtonVariants.Danger];

    /// <summary>The icons the Icon Buttons take turns in.</summary>
    private static readonly string[] _icons = ["star", "copy", "trash-2", "settings", "search", "x", "plus", "check"];

    /// <summary>Gives the window an Input Event, as the platform does.</summary>
    private readonly Action<InputEvent> _send;

    /// <summary>Runs the requested frame and waits until it is presented.</summary>
    private readonly Action _renderFrames;

    /// <summary>The places the pointer visits, the middle of each Icon Button in turn.</summary>
    private readonly Point[] _places = new Point[Columns * Rows];

    /// <summary>The number of moves sent.</summary>
    private int _moves;

    /// <summary>Creates a Scenario that has mounted its Icon Buttons in a window and sent no input.</summary>
    /// <param name="window">The window, of <see cref="WindowSize"/>, opened with <see cref="CreateEnvironment"/>.</param>
    /// <param name="send">Gives the window an Input Event, as the platform does.</param>
    /// <param name="renderFrames">Runs the requested frame and waits until it is presented.</param>
    public IconButtonScenario(Window window, Action<InputEvent> send, Action renderFrames)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(send);
        ArgumentNullException.ThrowIfNull(renderFrames);

        _send = send;
        _renderFrames = renderFrames;

        for (var i = 0; i < _places.Length; i++)
        {
            var props = new IconButtonProps(_icons[i % _icons.Length], $"Action {i:D4}") { Variant = _variants[(i / Columns) % _variants.Length] };
            var button = window.Mount(IconButton.Create, props);
            button.Position = new Point(8f + (i % Columns * 52f), 8f + (i / Columns * 34f));
            _places[i] = new Point(button.Position.X + 16f, button.Position.Y + 16f);
        }

        _renderFrames();
    }

    /// <summary>Creates the Environment the window is opened with: the Gooey Theme.</summary>
    /// <param name="fontFamily">The font family to set the text and the icons in, or <see langword="null"/> for the Theme's own, which are Segoe UI and Lucide.</param>
    /// <returns>The Environment.</returns>
    public static EnvironmentValues CreateEnvironment(string? fontFamily = null) =>
        EnvironmentValues.Empty.WithTheme(fontFamily is null ? GooeyTheme.Theme : GooeyTheme.Theme.Derive().With(GooeyTokens.FontBody, new Font(fontFamily, 13f)).With(GooeyTokens.FontIcon, new Font(fontFamily, 16f)));

    /// <summary>Moves the pointer onto the next Icon Button and runs the frame it changes.</summary>
    public void HoverNext()
    {
        var place = _places[_moves++ % _places.Length];
        _send(DenseRun.Pointer(PointerEventKind.Move, place, PointerButtons.None, PointerButtons.None));
        _renderFrames();
    }
}
