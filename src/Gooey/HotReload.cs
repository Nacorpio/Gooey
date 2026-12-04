using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection.Metadata;

[assembly: MetadataUpdateHandler(typeof(Gooey.HotReload))]

namespace Gooey;

/// <summary>Mounts the affected Components again after .NET Hot Reload updates the code of a running app.</summary>
/// <remarks>
/// <para>
/// .NET finds this class and calls <see cref="UpdateApplication"/> after each update, for example under
/// <c>dotnet watch</c>, so an app needs no code for Hot Reload. At the next frame of each window, every affected
/// Component is unmounted, which runs its cleanup, and mounted again with the same props, in the same Environment and
/// at the same place. The <see cref="Strategy"/> decides which Components are affected. A handle to the Element a
/// Component returned stays valid.
/// </para>
/// <para>
/// A Signal kept outside a Component that is mounted again, such as in a service, in the props or in a Component that
/// is not affected, keeps its value. What the Component created itself is created again. So is everything inside its
/// Element: Elements and Bindings that other code gave the Element after the Component returned are gone, unless that
/// code runs again too.
/// </para>
/// <para>
/// A Component that throws while it is mounted again leaves an empty Element in its place and is reported through
/// <see cref="Failed"/>. The next update tries it again.
/// </para>
/// <para>
/// Hot Reload follows the <c>MetadataUpdaterSupport</c> property of the app's build, which the .NET SDK sets to
/// <see langword="false"/> in every configuration but <c>Debug</c>. Gooey then keeps nothing for Hot Reload, and
/// trimming and NativeAOT remove its code.
/// </para>
/// </remarks>
/// <example>
/// <code language="csharp">
/// HotReload.Failed += failure =&gt; log.Error(failure.Exception, "A Component failed after an update.");
/// </code>
/// </example>
public static class HotReload
{
    /// <summary>The name of the feature switch the .NET SDK writes from the <c>MetadataUpdaterSupport</c> build property.</summary>
    private const string FeatureSwitch = "System.Reflection.Metadata.MetadataUpdater.IsSupported";

    /// <summary>Guards the windows and the types that declare Components.</summary>
    private static readonly Lock _gate = new();

    /// <summary>The trackers of the windows that are open.</summary>
    private static readonly List<ReloadTracker> _windows = [];

    /// <summary>The types that declare a Component that was mounted.</summary>
    private static readonly HashSet<Type> _componentTypes = [];

    /// <summary>Gets whether this process keeps what Hot Reload needs to mount Components again.</summary>
    /// <remarks>
    /// <para>
    /// It is <see langword="true"/> in a <c>Debug</c> build, whether or not a tool is there to update its code, and
    /// <see langword="false"/> in a <c>Release</c> build, even under a debugger.
    /// </para>
    /// </remarks>
    [FeatureSwitchDefinition(FeatureSwitch)]
    public static bool IsSupported { get; } = AppContext.TryGetSwitch(FeatureSwitch, out var isOn) ? isOn : MetadataUpdater.IsSupported;

    /// <summary>Gets or sets what decides which Components an update affects. The default is <see cref="DeclaringTypeHotReloadStrategy.Default"/>.</summary>
    /// <exception cref="ArgumentNullException">The property is set to <see langword="null"/>.</exception>
    public static IHotReloadStrategy Strategy
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            field = value;
        }
    } = DeclaringTypeHotReloadStrategy.Default;

    /// <summary>Occurs on the UI thread of a window for each exception thrown while it applies an update.</summary>
    /// <remarks>
    /// <para>While nothing handles it, each failure is written to the standard error stream and to the debugger.</para>
    /// </remarks>
    public static event Action<HotReloadFailure>? Failed;

    /// <summary>Mounts the affected Components of every open window again, at the next frame of each. .NET Hot Reload calls this after an update.</summary>
    /// <param name="updatedTypes">The types whose code changed, or <see langword="null"/> when they are not known.</param>
    /// <remarks>
    /// <para>The method can be called from any thread. It does nothing where <see cref="IsSupported"/> is <see langword="false"/>.</para>
    /// </remarks>
    public static void UpdateApplication(Type[]? updatedTypes)
    {
        if (!IsSupported)
            return;

        ReloadTracker[] windows;
        lock (_gate)
            windows = [.. _windows];

        foreach (var window in windows)
            window.Request(updatedTypes);
    }

    /// <summary>Includes a window in the updates from now on.</summary>
    /// <param name="window">The tracker of the window.</param>
    internal static void Register(ReloadTracker window)
    {
        lock (_gate)
            _windows.Add(window);
    }

    /// <summary>Leaves a window out of the updates from now on.</summary>
    /// <param name="window">The tracker of the window.</param>
    internal static void Unregister(ReloadTracker window)
    {
        lock (_gate)
            _windows.Remove(window);
    }

    /// <summary>Remembers the type that declares a Component that was mounted.</summary>
    /// <param name="component">The Component.</param>
    internal static void Declare(Delegate component)
    {
        if (component.Method.DeclaringType is not { } type)
            return;

        lock (_gate)
            _componentTypes.Add(type);
    }

    /// <summary>Gets the types that declare a Component that was mounted.</summary>
    /// <returns>A copy of the types.</returns>
    internal static IReadOnlySet<Type> ComponentTypes()
    {
        lock (_gate)
            return new HashSet<Type>(_componentTypes);
    }

    /// <summary>Reports an exception thrown while an update was applied.</summary>
    /// <param name="failure">The failure.</param>
    internal static void Report(HotReloadFailure failure)
    {
        if (Failed is { } failed)
        {
            failed(failure);
            return;
        }

        var message = $"Hot Reload: {failure}";
        Console.Error.WriteLine(message);
        Debugger.Log(0, "Gooey", message + Environment.NewLine);
    }
}
