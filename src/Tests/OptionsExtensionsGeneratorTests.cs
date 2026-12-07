public class OptionsExtensionsGeneratorTests
{
    // Regenerates the PlaywrightOptionsExtensions files in Verify.Playwright.
    // Fails when anything changed, so a Playwright update that adds or removes options
    // is caught. Rerun after a failure (and commit the changed files) to pass.
    [Test]
    public async Task Generate()
    {
        var directory = Path.Combine(
            SourceDirectory(),
            "..",
            "Verify.Playwright",
            "OptionsExtensions");
        Directory.CreateDirectory(directory);

        var files = OptionsExtensionsGenerator.Generate();
        var changed = new List<string>();

        foreach (var (name, content) in files)
        {
            var path = Path.Combine(directory, name);
            if (File.Exists(path) &&
                await File.ReadAllTextAsync(path) == content)
            {
                continue;
            }

            await File.WriteAllTextAsync(path, content);
            changed.Add(name);
        }

        foreach (var path in Directory.EnumerateFiles(directory, "*.cs"))
        {
            var name = Path.GetFileName(path);
            if (files.ContainsKey(name))
            {
                continue;
            }

            File.Delete(path);
            changed.Add(name);
        }

        await Assert.That(changed).IsEmpty();
    }

    static string SourceDirectory([CallerFilePath] string path = "") =>
        Path.GetDirectoryName(path)!;
}
