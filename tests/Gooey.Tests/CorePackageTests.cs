using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

/// <summary>Tests that the core package contains no platform or GPU code (ADR-0021).</summary>
public sealed class CorePackageTests
{
    /// <summary>Checks that the core references only the .NET libraries.</summary>
    [Test]
    public async Task The_core_references_only_dotnet_libraries()
    {
        using var core = OpenCore();
        var metadata = core.GetMetadataReader();

        var others = metadata.AssemblyReferences
            .Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name))
            .Where(static name => name != "System" && !name.StartsWith("System.", StringComparison.Ordinal) && name != "netstandard")
            .ToArray();

        await Assert.That(others).IsEmpty();
    }

    /// <summary>Checks that no method of the core calls native code.</summary>
    [Test]
    public async Task The_core_has_no_native_imports()
    {
        using var core = OpenCore();
        var metadata = core.GetMetadataReader();

        var imports = metadata.MethodDefinitions
            .Select(metadata.GetMethodDefinition)
            .Where(static method => method.Attributes.HasFlag(MethodAttributes.PinvokeImpl))
            .Select(method => metadata.GetString(method.Name))
            .ToArray();

        await Assert.That(imports).IsEmpty();
    }

    /// <summary>Helper: opens the core assembly that the tests were built against.</summary>
    /// <returns>A reader of the core assembly's metadata.</returns>
    private static PEReader OpenCore() => new(File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Gooey.dll")));
}
