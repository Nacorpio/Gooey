using Gooey.Input;

namespace Gooey.Components;

/// <summary>A <see cref="Behavior"/> that makes an Element switch a Boolean <see cref="Signal{T}"/> on and off when it is invoked, and shows the value on the <see cref="PartStyler"/>s of its Parts.</summary>
/// <remarks>
/// <para>
/// It sits on top of a <see cref="Pressable"/>, which does the pointer and the keyboard: a click, Space and
/// <see cref="Toggle"/> all end in the same flip of the Signal and the same <see cref="Toggled"/> event, so a Component
/// connects one handler, such as a <see cref="CommandInvocation"/>. Writing the Signal from elsewhere shows on
/// the Element too, and raises nothing.
/// </para>
/// <para>
/// The value shows as a Style Variant, not as an Interaction State: the Stylers get <see cref="UncheckedVariant"/> when
/// the Signal is <see langword="false"/>, <see cref="CheckedVariant"/> when it is <see langword="true"/>, and
/// <see cref="MixedVariant"/> while the optional mixed Signal is <see langword="true"/>, which wins. It
/// is a mixed value that toggling clears: the Element becomes checked, as a native Checkbox does. A change redraws only
/// the Parts whose look changed and allocates nothing.
/// </para>
/// <para>
/// <see cref="Automation"/> declares the role, name and state of the Pressable plus <see cref="AutomationStates.Checked"/>
/// or <see cref="AutomationStates.Mixed"/>, as data.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var isOn = new Signal&lt;bool&gt;(false);
/// var box = setup.AddBox(new Rect(0f, 0f, 24f, 24f), Color.White);
/// var toggleable = box.AddToggleable(isOn, setup.Style(box, tagPart));
/// toggleable.Toggled += on =&gt; Console.WriteLine(on);
/// </code>
/// </example>
public sealed class Toggleable : Behavior
{
    /// <summary>The Behavior that turns input into invocations.</summary>
    private readonly Pressable _pressable;

    /// <summary>The value.</summary>
    private readonly Signal<bool> _isChecked;

    /// <summary>The mixed flag, or <see langword="null"/> for an Element that is never mixed.</summary>
    private readonly Signal<bool>? _isMixed;

    /// <summary>The Stylers whose Variant the Behavior sets.</summary>
    private readonly PartStyler[] _stylers;

    /// <summary>The subscriptions to the Signals, which end when the Behavior is detached.</summary>
    private readonly List<IDisposable> _subscriptions = [];

    /// <summary>Creates a Behavior that toggles a Signal when a Pressable is invoked.</summary>
    /// <param name="pressable">The Pressable of the Element, which the Behavior listens to. Attach it to the same Element.</param>
    /// <param name="isChecked">The value to toggle.</param>
    /// <param name="isMixed">The mixed flag, or <see langword="null"/> for an Element that is never mixed.</param>
    /// <param name="stylers">The Stylers of the Parts that look different when the value is on. The Behavior copies them.</param>
    /// <exception cref="ArgumentNullException"><paramref name="pressable"/> or <paramref name="isChecked"/> is <see langword="null"/>.</exception>
    public Toggleable(Pressable pressable, Signal<bool> isChecked, Signal<bool>? isMixed, params ReadOnlySpan<PartStyler> stylers)
    {
        ArgumentNullException.ThrowIfNull(pressable);
        ArgumentNullException.ThrowIfNull(isChecked);

        _pressable = pressable;
        _isChecked = isChecked;
        _isMixed = isMixed;
        _stylers = stylers.ToArray();
    }

    /// <summary>Occurs after the value was toggled by the pointer, the keyboard or <see cref="Toggle"/>, with the new value, which is <see langword="true"/> when the Element is on.</summary>
    public event Action<bool>? Toggled;

    /// <summary>Gets or sets the Style Variant the Stylers get while the value is off. The default is <see cref="StyleVariant.Default"/>.</summary>
    public StyleVariant UncheckedVariant { get; set; }

    /// <summary>Gets or sets the Style Variant the Stylers get while the value is on. The default is <see cref="ToggleVariants.Checked"/>.</summary>
    public StyleVariant CheckedVariant { get; set; } = ToggleVariants.Checked;

    /// <summary>Gets or sets the Style Variant the Stylers get while the value is mixed. The default is <see cref="ToggleVariants.Mixed"/>.</summary>
    public StyleVariant MixedVariant { get; set; } = ToggleVariants.Mixed;

    /// <summary>Gets whether the value is on.</summary>
    public bool IsChecked => _isChecked.Value;

    /// <summary>Gets whether the value is mixed, which only an Element made with a mixed Signal can be.</summary>
    public bool IsMixed => _isMixed?.Value == true;

    /// <summary>Gets the Pressable the Behavior listens to, for what is not toggling, such as its role.</summary>
    public Pressable Pressable => _pressable;

    /// <summary>Gets the role, name and state the Element declares for the Automation Tree, with whether it is on or mixed.</summary>
    public AutomationDeclaration Automation
    {
        get
        {
            var declared = _pressable.Automation;
            var states = declared.States & ~AutomationStates.Pressed;
            if (IsMixed)
                states |= AutomationStates.Mixed;
            else if (IsChecked)
                states |= AutomationStates.Checked;

            return declared with { States = states };
        }
    }

    /// <summary>Toggles the value, as a click does.</summary>
    /// <returns><see langword="true"/> when the Element is enabled and the value was toggled; <see langword="false"/> when it is disabled.</returns>
    public bool Toggle() => _pressable.Invoke();

    /// <inheritdoc/>
    public override void Handle(in InputEvent input, ref InputContext context)
    {
    }

    /// <inheritdoc/>
    protected override void OnAttached()
    {
        _pressable.Invoked += OnInvoked;
        _subscriptions.Add(_isChecked.Subscribe(this, static (toggleable, _) => toggleable.Show()));
        if (_isMixed is not null)
            _subscriptions.Add(_isMixed.Subscribe(this, static (toggleable, _) => toggleable.Show()));

        Show();
    }

    /// <inheritdoc/>
    protected override void OnDetached()
    {
        _pressable.Invoked -= OnInvoked;
        foreach (var subscription in _subscriptions)
            subscription.Dispose();

        _subscriptions.Clear();
    }

    /// <summary>Flips the value, because the Element was invoked.</summary>
    private void OnInvoked()
    {
        if (IsMixed)
        {
            _isMixed!.Value = false;
            _isChecked.Value = true;
        }
        else
        {
            _isChecked.Value = !_isChecked.Value;
        }

        Toggled?.Invoke(_isChecked.Value);
    }

    /// <summary>Writes the Variant of the value to the Stylers.</summary>
    private void Show()
    {
        var variant = IsMixed ? MixedVariant : _isChecked.Value ? CheckedVariant : UncheckedVariant;
        foreach (var styler in _stylers)
            styler.Variant = variant;
    }
}
