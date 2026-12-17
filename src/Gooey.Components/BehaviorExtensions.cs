using Gooey.Input;

namespace Gooey.Components;

/// <summary>Methods that attach the public Behaviors of the built-in Components to any Element.</summary>
/// <remarks>
/// <para>
/// They are the same calls a built-in Component makes, so an app or an Extension makes an Element behave like a Button
/// without a Button.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var card = setup.AddBox(new Rect(0f, 0f, 160f, 80f), Color.White);
/// var styler = setup.Style(card, cardPart);
///
/// card.AddHoverable(styler);
/// card.AddPressable(styler).Invoked += () =&gt; Open();
/// </code>
/// </example>
public static class BehaviorExtensions
{
    /// <summary>Attaches a <see cref="Hoverable"/> to an Element.</summary>
    /// <param name="element">The Element.</param>
    /// <param name="stylers">The Stylers of the Parts that change with hover.</param>
    /// <returns>The Behavior.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public static Hoverable AddHoverable(this Element element, params ReadOnlySpan<PartStyler> stylers) => element.AddBehavior(new Hoverable(stylers));

    /// <summary>Attaches a <see cref="Hoverable"/> to a Box.</summary>
    /// <param name="box">The Box.</param>
    /// <param name="stylers">The Stylers of the Parts that change with hover.</param>
    /// <returns>The Behavior.</returns>
    /// <exception cref="InvalidOperationException">The Box was removed, or the method is called from a thread other than the UI thread.</exception>
    public static Hoverable AddHoverable(this Box box, params ReadOnlySpan<PartStyler> stylers) => box.AddBehavior(new Hoverable(stylers));

    /// <summary>Makes an Element focusable and attaches a <see cref="Pressable"/> to it.</summary>
    /// <param name="element">The Element.</param>
    /// <param name="stylers">The Stylers of the Parts that change while pressed.</param>
    /// <returns>The Behavior.</returns>
    /// <exception cref="InvalidOperationException">The Element was removed, or the method is called from a thread other than the UI thread.</exception>
    public static Pressable AddPressable(this Element element, params ReadOnlySpan<PartStyler> stylers)
    {
        element.IsFocusable = true;

        return element.AddBehavior(new Pressable(stylers));
    }

    /// <summary>Makes a Box focusable and attaches a <see cref="Pressable"/> to it.</summary>
    /// <param name="box">The Box.</param>
    /// <param name="stylers">The Stylers of the Parts that change while pressed.</param>
    /// <returns>The Behavior.</returns>
    /// <exception cref="InvalidOperationException">The Box was removed, or the method is called from a thread other than the UI thread.</exception>
    public static Pressable AddPressable(this Box box, params ReadOnlySpan<PartStyler> stylers)
    {
        box.IsFocusable = true;

        return box.AddBehavior(new Pressable(stylers));
    }
}
