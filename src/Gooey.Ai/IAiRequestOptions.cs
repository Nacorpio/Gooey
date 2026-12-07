namespace Gooey.Ai;

/// <summary>Settings that only one AI Provider understands, carried on a request next to the settings every provider shares.</summary>
/// <remarks>
/// <para>A provider package defines its own options type that implements this interface. A provider reads the options of its own type and ignores all others, so one request can carry the options of several providers and be sent to any of them.</para>
/// </remarks>
public interface IAiRequestOptions;
