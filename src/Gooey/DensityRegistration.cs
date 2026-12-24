namespace Gooey;

/// <summary>The outcome of registering a Density.</summary>
/// <param name="Density">The Density that was registered, or that already held the name when it was refused.</param>
/// <param name="IsValid"><see langword="true"/> when the definition had no problem.</param>
/// <param name="Messages">What is wrong, one message for each problem, each naming the Density and the Token. Empty when <paramref name="IsValid"/>.</param>
public sealed record DensityRegistration(Density Density, bool IsValid, IReadOnlyList<string> Messages);
