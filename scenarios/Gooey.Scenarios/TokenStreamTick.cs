namespace Gooey.Scenarios;

/// <summary>What one tick of the display did in the token stream Scenario.</summary>
/// <param name="NewTokens">The number of tokens written to the reply before the frame of the tick.</param>
/// <param name="IsPresented">Whether the tick presented a frame.</param>
/// <param name="FrameTime">The time from the start of the frame on the UI thread until it was presented, or close to zero when none was.</param>
/// <param name="AllocatedBytes">The bytes allocated by the frame of the tick: on the UI thread by its updates and its build, and on the render thread.</param>
/// <param name="ShapedTextElements">The number of Text Elements shaped for the frame.</param>
public readonly record struct TokenStreamTick(int NewTokens, bool IsPresented, TimeSpan FrameTime, long AllocatedBytes, int ShapedTextElements);
