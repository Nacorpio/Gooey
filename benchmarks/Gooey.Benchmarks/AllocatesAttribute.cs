namespace Gooey.Benchmarks;

/// <summary>Marks a benchmark that allocates by nature, such as one that builds a Theme, so the check that steady frames allocate nothing leaves it out.</summary>
/// <remarks>
/// <para>
/// <c>eng/Measure-Layout.ps1</c> judges such a benchmark against the limit in <c>allocatedBytesLimits</c> of
/// <c>eng/performance-baselines.json</c> instead.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AllocatesAttribute : Attribute;
