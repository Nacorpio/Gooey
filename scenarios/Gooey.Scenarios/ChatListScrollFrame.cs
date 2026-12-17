namespace Gooey.Scenarios;

/// <summary>What one step of the Chat List scroll Scenario did.</summary>
/// <param name="IsPresented">Whether the step presented a frame.</param>
/// <param name="FrameTime">The time from the input of the step until its frame was recorded, or until nothing was found to draw.</param>
/// <param name="UiAllocatedBytes">The bytes the UI thread allocated for the step: for the input, the updates and the build of the frame.</param>
/// <param name="RenderAllocatedBytes">The bytes the render thread allocated while it recorded and presented the frame, or <c>0</c> when none was presented.</param>
public readonly record struct ChatListScrollFrame(bool IsPresented, TimeSpan FrameTime, long UiAllocatedBytes, long RenderAllocatedBytes)
{
    /// <summary>Gets the bytes allocated by the step on both threads.</summary>
    public long AllocatedBytes => UiAllocatedBytes + RenderAllocatedBytes;
}
