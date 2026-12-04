namespace Gooey;

/// <summary>Marks a property of an Element handle that a Signal can be bound to, for which a method named <c>Bind</c> followed by the property name is generated.</summary>
/// <remarks>
/// <para>
/// The property needs a set accessor that is not init-only, in a top-level, non-generic partial type that converts
/// implicitly to <see cref="Element"/>; a struct must also be readonly. The Binding ends with that Element. The
/// generated method is as accessible as the set accessor, and the generator reports an error for a property it cannot
/// bind.
/// </para>
/// <para>
/// The package of the source generators must be referenced as an analyzer, as it is for Commands.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// public readonly partial struct Meter(Box bar)
/// {
///     public Box Bar { get; } = bar;
///
///     [SignalBindable]
///     public float Level
///     {
///         get =&gt; Bar.Bounds.Width / 40f;
///         set
///         {
///             var box = Bar;
///             box.Bounds = box.Bounds with { Width = value * 40f };
///         }
///     }
///
///     public static implicit operator Element(Meter meter) =&gt; meter.Bar;
/// }
///
/// meter.BindLevel(level);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SignalBindableAttribute : Attribute;
