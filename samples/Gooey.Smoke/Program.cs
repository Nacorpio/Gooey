namespace Gooey.Smoke;

/// <summary>The NativeAOT smoke app, which CI publishes and runs to prove the packages stay trim- and AOT-clean.</summary>
public static class Program
{
    /// <summary>Runs the smoke app.</summary>
    /// <returns><c>0</c> when the app ran to a clean exit.</returns>
    public static int Main()
    {
        Console.WriteLine("Gooey smoke app ran to a clean exit.");

        return 0;
    }
}
