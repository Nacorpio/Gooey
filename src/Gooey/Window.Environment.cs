using Gooey.Commands;
using Gooey.Platform;

namespace Gooey;

/// <content>The Environment of the window.</content>
public sealed partial class Window
{
    /// <summary>Gets the Environment of the window: the values the app provided when it created the window, and the window's own services.</summary>
    /// <remarks>
    /// <para>
    /// The window provides a <see cref="CommandRegistry"/> of its own, its <see cref="Gooey.FrameQueue"/>, its <see cref="Gooey.AnimationClock"/>,
    /// the <see cref="IPictureDecoder"/>, the <see cref="Input.IGestureSettings"/> and the <see cref="TimeProvider"/> of its platform, and itself, as <see cref="Window"/>. A value of one of these types in <see cref="WindowOptions.Environment"/> replaces the
    /// window's, for example to share one Command registry between the windows of an app.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code language="csharp">
    /// window.Environment.Get&lt;CommandRegistry&gt;().Register&lt;SendMessage&gt;(command =&gt; composer.Send(command.Text));
    /// </code>
    /// </example>
    public EnvironmentValues Environment { get; }

    /// <summary>Adds the window's own services where the app provided no value of their type.</summary>
    /// <param name="provided">The values of the app.</param>
    /// <returns>The Environment of the window.</returns>
    private EnvironmentValues CreateEnvironment(EnvironmentValues provided)
    {
        ArgumentNullException.ThrowIfNull(provided);

        return provided
            .WithDefault(new CommandRegistry())
            .WithDefault(FrameQueue)
            .WithDefault(AnimationClock)
            .WithDefault(_platform.PictureDecoder)
            .WithDefault(_platform.Gestures)
            .WithDefault(_platform.Time)
            .WithDefault(this);
    }
}
