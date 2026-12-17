namespace Gooey.Components;

/// <summary>Declares that one property of a Part changes over time when its state changes, instead of at once.</summary>
/// <remarks>
/// <para>
/// A Transition is data that a Visual declares (ADR-0005, ADR-0009): the framework advances it and no code runs per frame.
/// The duration is a Token, so a Theme sets how fast the Components move, and reduced motion shortens it. Transitions
/// take effect when the Animation milestone (M6) lands; until then a state change is immediate, and the golden images do
/// not change when Transitions start working.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var fade = new StyleTransition("Button.Root", "fill", GooeyTokens.MotionFast);
/// </code>
/// </example>
/// <param name="Part">The name of the Part, such as <c>Button.Root</c>.</param>
/// <param name="Property">The property that changes over time, such as <c>fill</c> or <c>text-color</c>.</param>
/// <param name="Duration">The Token that holds how long the change takes.</param>
public sealed record StyleTransition(string Part, string Property, Token<TimeSpan> Duration);
