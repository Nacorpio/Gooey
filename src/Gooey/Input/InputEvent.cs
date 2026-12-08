using System.Runtime.CompilerServices;

namespace Gooey.Input;

/// <summary>One user input that reaches an Element: a pointer report or a wheel report, with key presses to follow.</summary>
/// <remarks>
/// <para>
/// An Input Event is a <c>[Union]</c> struct with the non-boxing access pattern, <see cref="HasValue"/> and
/// <see cref="TryGetValue(out PointerInput)"/>, not a C# <c>union</c> declaration, which would box every struct case.
/// Creating, passing and matching one allocates nothing, and the compiler checks that a <see langword="switch"/>
/// handles every case.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// var input = new InputEvent(new PointerInput(PointerEventKind.Move, new Point(12f, 30f)));
///
/// if (input.TryGetValue(out PointerInput pointer))
///     Console.WriteLine($"{pointer.Kind} at {pointer.Position}");
/// </code>
/// </example>
[Union]
public readonly struct InputEvent : IUnion
{
    /// <summary>The case.</summary>
    private readonly InputEventKind _kind;

    /// <summary>The pointer report, when the case is <see cref="InputEventKind.Pointer"/>.</summary>
    private readonly PointerInput _pointer;

    /// <summary>The wheel report, when the case is <see cref="InputEventKind.Wheel"/>.</summary>
    private readonly WheelInput _wheel;

    /// <summary>The keyboard report, when the case is <see cref="InputEventKind.Key"/>.</summary>
    private readonly KeyInput _key;

    /// <summary>Creates an Input Event that holds a pointer report.</summary>
    /// <param name="value">The report.</param>
    public InputEvent(PointerInput value)
    {
        _kind = InputEventKind.Pointer;
        _pointer = value;
    }

    /// <summary>Creates an Input Event that holds a wheel report.</summary>
    /// <param name="value">The report.</param>
    public InputEvent(WheelInput value)
    {
        _kind = InputEventKind.Wheel;
        _wheel = value;
    }

    /// <summary>Creates an Input Event that holds a keyboard report.</summary>
    /// <param name="value">The report.</param>
    public InputEvent(KeyInput value)
    {
        _kind = InputEventKind.Key;
        _key = value;
    }

    /// <summary>Gets the case the Input Event holds.</summary>
    public InputEventKind Kind => _kind;

    /// <summary>Gets the <see cref="System.Diagnostics.Stopwatch"/> timestamp at which the platform received the Input Event, or <c>0</c> when it holds nothing or the platform did not stamp it.</summary>
    public long Timestamp => _kind switch
    {
        InputEventKind.Pointer => _pointer.Timestamp,
        InputEventKind.Wheel => _wheel.Timestamp,
        InputEventKind.Key => _key.Timestamp,
        _ => 0,
    };

    /// <summary>Gets what the Input Event holds, boxed, or <see langword="null"/> when it holds nothing. Prefer <see cref="TryGetValue(out PointerInput)"/>, which does not box.</summary>
    public object? Value => _kind switch
    {
        InputEventKind.Pointer => _pointer,
        InputEventKind.Wheel => _wheel,
        InputEventKind.Key => _key,
        _ => null,
    };

    /// <summary>Gets whether the Input Event holds a case.</summary>
    public bool HasValue => _kind != InputEventKind.None;

    /// <summary>Gets the pointer report without boxing it.</summary>
    /// <param name="value">The report, or the default value when the Input Event holds another case.</param>
    /// <returns><see langword="true"/> when the Input Event is a pointer report.</returns>
    public bool TryGetValue(out PointerInput value)
    {
        value = _pointer;

        return _kind == InputEventKind.Pointer;
    }

    /// <summary>Gets the wheel report without boxing it.</summary>
    /// <param name="value">The report, or the default value when the Input Event holds another case.</param>
    /// <returns><see langword="true"/> when the Input Event is a wheel report.</returns>
    public bool TryGetValue(out WheelInput value)
    {
        value = _wheel;

        return _kind == InputEventKind.Wheel;
    }

    /// <summary>Gets the keyboard report without boxing it.</summary>
    /// <param name="value">The report, or the default value when the Input Event holds another case.</param>
    /// <returns><see langword="true"/> when the Input Event is a keyboard report.</returns>
    public bool TryGetValue(out KeyInput value)
    {
        value = _key;

        return _kind == InputEventKind.Key;
    }
}
