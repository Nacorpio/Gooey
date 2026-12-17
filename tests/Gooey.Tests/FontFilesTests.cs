using Gooey.Platform;

/// <summary>Tests the registry of font files that packages ship, which a font system consults for a family the operating system lacks.</summary>
public sealed class FontFilesTests
{
    /// <summary>Checks that a registered file is found by its family without regard to case, and that a replacement wins.</summary>
    [Test]
    public async Task A_registered_file_is_found_by_its_family_without_regard_to_case()
    {
        FontFiles.Register("Gooey Test Family A", "/fonts/a.ttf");
        FontFiles.Register("Gooey Test Family A", "/fonts/b.ttf", 2);

        var found = FontFiles.TryGet("gooey test family a", out var file);

        await Assert.That(found).IsTrue();
        await Assert.That(file).IsEqualTo(new FontFile("/fonts/b.ttf", 2));
    }

    /// <summary>Checks that a family nobody registered is not found.</summary>
    [Test]
    public async Task An_unregistered_family_is_not_found()
    {
        var found = FontFiles.TryGet("Gooey Test Family Nobody Registered", out var file);

        await Assert.That(found).IsFalse();
        await Assert.That(file).IsNull();
    }

    /// <summary>Checks that an empty family or path is refused.</summary>
    [Test]
    public async Task An_empty_family_or_path_is_refused()
    {
        await Assert.That(() => FontFiles.Register(string.Empty, "/fonts/a.ttf")).Throws<ArgumentException>();
        await Assert.That(() => FontFiles.Register("Gooey Test Family B", string.Empty)).Throws<ArgumentException>();
    }
}
