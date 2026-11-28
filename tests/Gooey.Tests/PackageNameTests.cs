using System.Reflection;

/// <summary>Tests that the packages take their names from the single name property.</summary>
public sealed class PackageNameTests
{
    /// <summary>Checks that the core assembly is named after the name property.</summary>
    [Test]
    public async Task The_core_assembly_is_named_after_the_name_property()
    {
        var productName = typeof(PackageNameTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(static attribute => attribute.Key == "ProductName")
            .Value;

        var core = System.Reflection.Assembly.Load(new AssemblyName(productName!));

        await Assert.That(core.GetName().Name).IsEqualTo("Gooey");
    }
}
