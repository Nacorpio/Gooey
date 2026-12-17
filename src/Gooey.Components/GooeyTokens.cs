using Gooey;

namespace Gooey.Components;

/// <summary>Declares the Tokens of the Gooey Theme: the names and types every built-in Component and every custom Theme share (ADR-0014).</summary>
/// <remarks>
/// <para>
/// Token names and value types are a public contract: a Theme sets a Token by its name, so a rename breaks every custom
/// Theme and needs a deprecation path (ADR-0023). A Token added in a later version takes its default in every existing
/// Theme, which is the value of the light Theme Variant.
/// </para>
/// <para>
/// The Tokens fall into groups by the start of their names: <c>color.</c> roles, <c>space.</c> steps, <c>size.</c> of
/// controls, <c>radius.</c> steps, <c>font.</c> ramp, <c>elevation.</c> shadows and <c>motion.</c> durations. A Component reads a
/// role, such as <see cref="Accent"/>, and never a color, so a Theme restyles it by setting Tokens only.
/// </para>
/// <para>
/// Spacing and sizes are given for the normal Density. A Density scales the <c>space.</c> steps and the control heights
/// (see <c>docs/specs/density</c>), and never the hit target minimum, the borders or the focus ring.
/// </para>
/// <para>
/// The registry that holds these Tokens is <see cref="Registry"/>. Apps and Extensions that add Tokens of their own
/// declare them in it, so a Theme that inherits from the <see cref="GooeyTheme"/> can set them too.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var accent = GooeyTokens.Accent;
/// var mine = GooeyTokens.Registry.Declare("chart.grid", new Color(0.8f, 0.8f, 0.8f), "The color of the grid lines of a chart.");
///
/// var theme = GooeyTheme.Theme.Derive().With(accent, new Color(0.18f, 0.49f, 0.2f)).With(mine, Color.Black);
/// </code>
/// </example>
public static class GooeyTokens
{
    /// <summary>Gets the registry that holds every Token of the Gooey Theme and the Tokens that apps and Extensions add to it.</summary>
    public static TokenRegistry Registry { get; } = new();


    /// <summary>The color behind the whole window.</summary>
    public static readonly Token<Color> Background = Registry.Declare("color.background", Hex("#FFFFFF"), "The color behind the whole window.");

    /// <summary>The color of a panel, a list or a card on the background.</summary>
    public static readonly Token<Color> Surface = Registry.Declare("color.surface", Hex("#F7F7F8"), "The color of a panel, a list or a card on the background.");

    /// <summary>The color of a surface that floats above others, such as a menu or a dialog.</summary>
    public static readonly Token<Color> SurfaceRaised = Registry.Declare("color.surface-raised", Hex("#FFFFFF"), "The color of a surface that floats above others, such as a menu or a dialog.");

    /// <summary>The color of the scrim behind a modal dialog, with its own transparency.</summary>
    public static readonly Token<Color> Overlay = Registry.Declare("color.overlay", Hex("#18181B73"), "The color of the scrim behind a modal dialog, with its own transparency.");

    /// <summary>The color of a thin border or divider.</summary>
    public static readonly Token<Color> Border = Registry.Declare("color.border", Hex("#E1E1E5"), "The color of a thin border or divider.");

    /// <summary>The color of the border of a control, which needs more contrast than a divider.</summary>
    public static readonly Token<Color> BorderStrong = Registry.Declare("color.border-strong", Hex("#80808A"), "The color of the border of a control, which needs more contrast than a divider.");

    /// <summary>The color of body text.</summary>
    public static readonly Token<Color> Text = Registry.Declare("color.text", Hex("#18181B"), "The color of body text.");

    /// <summary>The color of secondary text, such as a caption or a placeholder.</summary>
    public static readonly Token<Color> TextMuted = Registry.Declare("color.text-muted", Hex("#52525B"), "The color of secondary text, such as a caption or a placeholder.");

    /// <summary>The color of the text of a disabled control, which needs no minimum contrast.</summary>
    public static readonly Token<Color> TextDisabled = Registry.Declare("color.text-disabled", Hex("#A1A1AA"), "The color of the text of a disabled control, which needs no minimum contrast.");

    /// <summary>The color of text drawn on the accent color.</summary>
    public static readonly Token<Color> TextOnAccent = Registry.Declare("color.text-on-accent", Hex("#FFFFFF"), "The color of text drawn on the accent color.");

    /// <summary>The color of text drawn on the danger color.</summary>
    public static readonly Token<Color> TextOnDanger = Registry.Declare("color.text-on-danger", Hex("#FFFFFF"), "The color of text drawn on the danger color.");

    /// <summary>The one accent color, which fills a primary action or a selected control.</summary>
    public static readonly Token<Color> Accent = Registry.Declare("color.accent", Hex("#2563EB"), "The one accent color, which fills a primary action or a selected control.");

    /// <summary>The accent color while the pointer is over it.</summary>
    public static readonly Token<Color> AccentHover = Registry.Declare("color.accent-hover", Hex("#1D4ED8"), "The accent color while the pointer is over it.");

    /// <summary>The accent color while it is pressed.</summary>
    public static readonly Token<Color> AccentPressed = Registry.Declare("color.accent-pressed", Hex("#1E40AF"), "The accent color while it is pressed.");

    /// <summary>A light tint of the accent, for a selected row or a highlight behind text.</summary>
    public static readonly Token<Color> AccentSubtle = Registry.Declare("color.accent-subtle", Hex("#DBEAFE"), "A light tint of the accent, for a selected row or a highlight behind text.");

    /// <summary>The accent color where it is the color of text or an icon, such as a link.</summary>
    public static readonly Token<Color> AccentText = Registry.Declare("color.accent-text", Hex("#1D4ED8"), "The accent color where it is the color of text or an icon, such as a link.");

    /// <summary>The color that fills a destructive action.</summary>
    public static readonly Token<Color> Danger = Registry.Declare("color.danger", Hex("#DC2626"), "The color that fills a destructive action.");

    /// <summary>The danger color while the pointer is over it.</summary>
    public static readonly Token<Color> DangerHover = Registry.Declare("color.danger-hover", Hex("#B91C1C"), "The danger color while the pointer is over it.");

    /// <summary>The danger color while it is pressed.</summary>
    public static readonly Token<Color> DangerPressed = Registry.Declare("color.danger-pressed", Hex("#991B1B"), "The danger color while it is pressed.");

    /// <summary>The danger color where it is the color of text or an icon, such as an error message.</summary>
    public static readonly Token<Color> DangerText = Registry.Declare("color.danger-text", Hex("#B91C1C"), "The danger color where it is the color of text or an icon, such as an error message.");

    /// <summary>The color that fills a positive state, such as a finished progress bar.</summary>
    public static readonly Token<Color> Success = Registry.Declare("color.success", Hex("#15803D"), "The color that fills a positive state, such as a finished progress bar.");

    /// <summary>The success color where it is the color of text or an icon.</summary>
    public static readonly Token<Color> SuccessText = Registry.Declare("color.success-text", Hex("#15803D"), "The success color where it is the color of text or an icon.");

    /// <summary>The color that fills a cautious state.</summary>
    public static readonly Token<Color> Warning = Registry.Declare("color.warning", Hex("#B45309"), "The color that fills a cautious state.");

    /// <summary>The warning color where it is the color of text or an icon.</summary>
    public static readonly Token<Color> WarningText = Registry.Declare("color.warning-text", Hex("#B45309"), "The warning color where it is the color of text or an icon.");

    /// <summary>The color of the face of a control, such as a button.</summary>
    public static readonly Token<Color> Control = Registry.Declare("color.control", Hex("#F1F1F3"), "The color of the face of a control, such as a button.");

    /// <summary>The face of a control while the pointer is over it.</summary>
    public static readonly Token<Color> ControlHover = Registry.Declare("color.control-hover", Hex("#E4E4E8"), "The face of a control while the pointer is over it.");

    /// <summary>The face of a control while it is pressed.</summary>
    public static readonly Token<Color> ControlPressed = Registry.Declare("color.control-pressed", Hex("#D4D4DA"), "The face of a control while it is pressed.");

    /// <summary>The face of a disabled control.</summary>
    public static readonly Token<Color> ControlDisabled = Registry.Declare("color.control-disabled", Hex("#F4F4F5"), "The face of a disabled control.");

    /// <summary>No color at all, for a Part that shows what is behind it until a state fills it, such as a ghost button or an unfocused focus ring.</summary>
    public static readonly Token<Color> Transparent = Registry.Declare("color.transparent", Hex("#00000000"), "No color at all, for a Part that shows what is behind it until a state fills it, such as a ghost button or an unfocused focus ring.");

    /// <summary>The color behind selected text.</summary>
    public static readonly Token<Color> Selection = Registry.Declare("color.selection", Hex("#B4D5FE"), "The color behind selected text.");

    /// <summary>The color of the ring around the Element that has keyboard focus.</summary>
    public static readonly Token<Color> FocusRing = Registry.Declare("color.focus-ring", Hex("#2563EB"), "The color of the ring around the Element that has keyboard focus.");

    /// <summary>No space.</summary>
    public static readonly Token<float> Space0 = Registry.Declare("space.0", 0f, "No space.");

    /// <summary>The smallest space, between an icon and its text.</summary>
    public static readonly Token<float> Space1 = Registry.Declare("space.1", 2f, "The smallest space, between an icon and its text.");

    /// <summary>A small space, between controls that belong together.</summary>
    public static readonly Token<float> Space2 = Registry.Declare("space.2", 4f, "A small space, between controls that belong together.");

    /// <summary>A space inside a compact control.</summary>
    public static readonly Token<float> Space3 = Registry.Declare("space.3", 6f, "A space inside a compact control.");

    /// <summary>The standard space, between controls and inside a card.</summary>
    public static readonly Token<float> Space4 = Registry.Declare("space.4", 8f, "The standard space, between controls and inside a card.");

    /// <summary>A space between groups of controls.</summary>
    public static readonly Token<float> Space5 = Registry.Declare("space.5", 12f, "A space between groups of controls.");

    /// <summary>A space around a section.</summary>
    public static readonly Token<float> Space6 = Registry.Declare("space.6", 16f, "A space around a section.");

    /// <summary>A space between sections.</summary>
    public static readonly Token<float> Space7 = Registry.Declare("space.7", 24f, "A space between sections.");

    /// <summary>The largest space, around a page.</summary>
    public static readonly Token<float> Space8 = Registry.Declare("space.8", 32f, "The largest space, around a page.");

    /// <summary>The height of a standard control, such as a button or a text box.</summary>
    public static readonly Token<float> SizeControlHeight = Registry.Declare("size.control-height", 28f, "The height of a standard control, such as a button or a text box.");

    /// <summary>The least width and height of anything that takes input, which no Density shrinks it below (WCAG 2.2, target size).</summary>
    public static readonly Token<float> SizeHitTargetMinimum = Registry.Declare("size.hit-target-minimum", 24f, "The least width and height of anything that takes input, which no Density shrinks it below (WCAG 2.2, target size).");

    /// <summary>The width and height of an icon.</summary>
    public static readonly Token<float> SizeIcon = Registry.Declare("size.icon", 16f, "The width and height of an icon.");

    /// <summary>The width and height of the box of a checkbox, inside its border.</summary>
    public static readonly Token<float> SizeCheckbox = Registry.Declare("size.checkbox", 16f, "The width and height of the box of a checkbox, inside its border.");

    /// <summary>The width of the track of a switch.</summary>
    public static readonly Token<float> SizeSwitchWidth = Registry.Declare("size.switch-width", 32f, "The width of the track of a switch.");

    /// <summary>The height of the track of a switch, which is also the diameter its thumb has before the room around it is taken off.</summary>
    public static readonly Token<float> SizeSwitchHeight = Registry.Declare("size.switch-height", 18f, "The height of the track of a switch, which is also the diameter its thumb has before the room around it is taken off.");

    /// <summary>The width of a thin border.</summary>
    public static readonly Token<float> SizeBorderWidth = Registry.Declare("size.border-width", 1f, "The width of a thin border.");

    /// <summary>The width of the focus ring.</summary>
    public static readonly Token<float> SizeFocusRingWidth = Registry.Declare("size.focus-ring-width", 2f, "The width of the focus ring.");

    /// <summary>No rounding.</summary>
    public static readonly Token<float> RadiusNone = Registry.Declare("radius.none", 0f, "No rounding.");

    /// <summary>The corner radius of a small element, such as a badge or a checkbox.</summary>
    public static readonly Token<float> RadiusSm = Registry.Declare("radius.sm", 2f, "The corner radius of a small element, such as a badge or a checkbox.");

    /// <summary>The corner radius of most controls.</summary>
    public static readonly Token<float> RadiusMd = Registry.Declare("radius.md", 4f, "The corner radius of most controls.");

    /// <summary>The corner radius of a card, a menu or a dialog.</summary>
    public static readonly Token<float> RadiusLg = Registry.Declare("radius.lg", 6f, "The corner radius of a card, a menu or a dialog.");

    /// <summary>The corner radius of a pill or a circle.</summary>
    public static readonly Token<float> RadiusFull = Registry.Declare("radius.full", 9999f, "The corner radius of a pill or a circle.");

    /// <summary>The font of small secondary text.</summary>
    public static readonly Token<Font> FontCaption = Registry.Declare("font.caption", new Font("Segoe UI", 11f), "The font of small secondary text.");

    /// <summary>The font of body text and controls.</summary>
    public static readonly Token<Font> FontBody = Registry.Declare("font.body", new Font("Segoe UI", 13f), "The font of body text and controls.");

    /// <summary>The font of a heading inside a panel.</summary>
    public static readonly Token<Font> FontSubtitle = Registry.Declare("font.subtitle", new Font("Segoe UI", 15f), "The font of a heading inside a panel.");

    /// <summary>The font of the title of a page or a dialog.</summary>
    public static readonly Token<Font> FontTitle = Registry.Declare("font.title", new Font("Segoe UI", 18f), "The font of the title of a page or a dialog.");

    /// <summary>The font of the largest heading.</summary>
    public static readonly Token<Font> FontHeading = Registry.Declare("font.heading", new Font("Segoe UI", 24f), "The font of the largest heading.");

    /// <summary>The font of code and numbers that line up.</summary>
    public static readonly Token<Font> FontMono = Registry.Declare("font.mono", new Font("Consolas", 12f), "The font of code and numbers that line up.");

    /// <summary>The icon font, which a Theme can replace to change the icon set.</summary>
    public static readonly Token<Font> FontIcon = Registry.Declare("font.icon", new Font("Lucide", 16f), "The icon font, which a Theme can replace to change the icon set.");

    /// <summary>How far the shadow of a low elevation is moved down, in pixels.</summary>
    public static readonly Token<float> ElevationLowOffsetY = Registry.Declare("elevation.low.offset-y", 1f, "How far the shadow of a low elevation is moved down, in pixels.");

    /// <summary>How far the shadow of a low elevation is blurred, in pixels.</summary>
    public static readonly Token<float> ElevationLowBlur = Registry.Declare("elevation.low.blur", 3f, "How far the shadow of a low elevation is blurred, in pixels.");

    /// <summary>The color of the shadow of a low elevation, with its own transparency.</summary>
    public static readonly Token<Color> ElevationLowColor = Registry.Declare("elevation.low.color", Hex("#00000026"), "The color of the shadow of a low elevation, with its own transparency.");

    /// <summary>How far the shadow of a medium elevation is moved down, in pixels.</summary>
    public static readonly Token<float> ElevationMediumOffsetY = Registry.Declare("elevation.medium.offset-y", 4f, "How far the shadow of a medium elevation is moved down, in pixels.");

    /// <summary>How far the shadow of a medium elevation is blurred, in pixels.</summary>
    public static readonly Token<float> ElevationMediumBlur = Registry.Declare("elevation.medium.blur", 12f, "How far the shadow of a medium elevation is blurred, in pixels.");

    /// <summary>The color of the shadow of a medium elevation, with its own transparency.</summary>
    public static readonly Token<Color> ElevationMediumColor = Registry.Declare("elevation.medium.color", Hex("#0000002E"), "The color of the shadow of a medium elevation, with its own transparency.");

    /// <summary>How far the shadow of a high elevation is moved down, in pixels.</summary>
    public static readonly Token<float> ElevationHighOffsetY = Registry.Declare("elevation.high.offset-y", 10f, "How far the shadow of a high elevation is moved down, in pixels.");

    /// <summary>How far the shadow of a high elevation is blurred, in pixels.</summary>
    public static readonly Token<float> ElevationHighBlur = Registry.Declare("elevation.high.blur", 28f, "How far the shadow of a high elevation is blurred, in pixels.");

    /// <summary>The color of the shadow of a high elevation, with its own transparency.</summary>
    public static readonly Token<Color> ElevationHighColor = Registry.Declare("elevation.high.color", Hex("#00000038"), "The color of the shadow of a high elevation, with its own transparency.");

    /// <summary>The duration of a small change, such as a hover.</summary>
    public static readonly Token<TimeSpan> MotionFast = Registry.Declare("motion.fast", TimeSpan.FromMilliseconds(100), "The duration of a small change, such as a hover.");

    /// <summary>The duration of most state changes.</summary>
    public static readonly Token<TimeSpan> MotionNormal = Registry.Declare("motion.normal", TimeSpan.FromMilliseconds(160), "The duration of most state changes.");

    /// <summary>The duration of a large change, such as a panel sliding in.</summary>
    public static readonly Token<TimeSpan> MotionSlow = Registry.Declare("motion.slow", TimeSpan.FromMilliseconds(250), "The duration of a large change, such as a panel sliding in.");


    /// <summary>Marks the Tokens that follow Density, and requires the contrast of the text and background pairs that every Theme must keep, which loading a Theme checks.</summary>
    static GooeyTokens()
    {
        Registry.ScaleWithDensity(Space1);
        Registry.ScaleWithDensity(Space2);
        Registry.ScaleWithDensity(Space3);
        Registry.ScaleWithDensity(Space4);
        Registry.ScaleWithDensity(Space5);
        Registry.ScaleWithDensity(Space6);
        Registry.ScaleWithDensity(Space7);
        Registry.ScaleWithDensity(Space8);
        Registry.ScaleWithDensity(SizeControlHeight, SizeHitTargetMinimum);

        Registry.RequireContrast(Text, Background);
        Registry.RequireContrast(Text, Surface);
        Registry.RequireContrast(Text, SurfaceRaised);
        Registry.RequireContrast(TextMuted, Background);
        Registry.RequireContrast(TextMuted, Surface);
        Registry.RequireContrast(TextMuted, SurfaceRaised);
        Registry.RequireContrast(Text, Control);
        Registry.RequireContrast(Text, ControlHover);
        Registry.RequireContrast(Text, ControlPressed);
        Registry.RequireContrast(Text, AccentSubtle);
        Registry.RequireContrast(TextMuted, Control);
        Registry.RequireContrast(TextOnAccent, Accent);
        Registry.RequireContrast(TextOnAccent, AccentHover);
        Registry.RequireContrast(TextOnAccent, AccentPressed);
        Registry.RequireContrast(TextOnDanger, Danger);
        Registry.RequireContrast(TextOnDanger, DangerHover);
        Registry.RequireContrast(TextOnDanger, DangerPressed);
        Registry.RequireContrast(AccentText, Background);
        Registry.RequireContrast(AccentText, Surface);
        Registry.RequireContrast(DangerText, Background);
        Registry.RequireContrast(DangerText, Surface);
        Registry.RequireContrast(SuccessText, Background);
        Registry.RequireContrast(SuccessText, Surface);
        Registry.RequireContrast(WarningText, Background);
        Registry.RequireContrast(WarningText, Surface);
        Registry.RequireContrast(FocusRing, Background, 3.0);
        Registry.RequireContrast(FocusRing, Surface, 3.0);
        Registry.RequireContrast(FocusRing, SurfaceRaised, 3.0);
        Registry.RequireContrast(FocusRing, Control, 3.0);
        Registry.RequireContrast(BorderStrong, Background, 3.0);
        Registry.RequireContrast(BorderStrong, Surface, 3.0);
        Registry.RequireContrast(BorderStrong, Control, 3.0);
    }

    /// <summary>Reads a color from CSS text that is known to be valid.</summary>
    /// <param name="css">The color, such as <c>#2563EB</c>.</param>
    /// <returns>The color.</returns>
    private static Color Hex(string css) => CssColor.ParseColor(css);
}
