using Microsoft.Playwright;

static class TestCompilation
{
    static List<MetadataReference> frameworkReferences = BuildFrameworkReferences();

    static List<MetadataReference> BuildFrameworkReferences()
    {
        var frameworkDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        return Directory
            .EnumerateFiles(frameworkDirectory, "*.dll")
            .Where(IsManagedAssembly)
            .Select(_ => (MetadataReference) MetadataReference.CreateFromFile(_))
            .ToList();
    }

    static bool IsManagedAssembly(string path)
    {
        try
        {
            AssemblyName.GetAssemblyName(path);
            return true;
        }
        catch (BadImageFormatException)
        {
            return false;
        }
    }

    static List<MetadataReference> playwrightReferences = WithDependencies(typeof(IPage).Assembly);

    static List<MetadataReference> verifyPlaywrightReferences =
    [
        .. WithDependencies(typeof(PlaywrightOptionsExtensions).Assembly),
        .. WithDependencies(typeof(VerifySettings).Assembly)
    ];

    // The assembly and the non framework assemblies it references. Playwright targets netstandard2.0,
    // so it needs Microsoft.Bcl.AsyncInterfaces
    static List<MetadataReference> WithDependencies(System.Reflection.Assembly assembly)
    {
        var frameworkDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(assembly.Location)
        };
        foreach (var name in assembly.GetReferencedAssemblies())
        {
            var location = System.Reflection.Assembly.Load(name).Location;
            if (Path.GetDirectoryName(location) != frameworkDirectory)
            {
                references.Add(MetadataReference.CreateFromFile(location));
            }
        }

        return references;
    }

    static IEnumerable<MetadataReference> References(bool includeVerifyPlaywright)
    {
        var references = frameworkReferences.Concat(playwrightReferences);
        if (includeVerifyPlaywright)
        {
            references = references.Concat(verifyPlaywrightReferences);
        }

        return references
            .GroupBy(_ => _.Display)
            .Select(_ => _.First());
    }

    public static Document CreateDocument(string source, bool includeVerifyPlaywright = true)
    {
        var projectId = ProjectId.CreateNewId();
        var documentId = DocumentId.CreateNewId(projectId);

        var solution = new AdhocWorkspace()
            .CurrentSolution
            .AddProject(projectId, "TestProject", "TestProject", LanguageNames.CSharp)
            .WithProjectCompilationOptions(
                projectId,
                new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary,
                    nullableContextOptions: NullableContextOptions.Enable))
            .WithProjectParseOptions(projectId, new CSharpParseOptions(LanguageVersion.Preview))
            .AddMetadataReferences(projectId, References(includeVerifyPlaywright))
            .AddDocument(documentId, "TestDocument.cs", source);

        return solution.GetDocument(documentId)!;
    }

    // Fails when the source has compile errors, so a test can not pass against broken code
    public static async Task<Compilation> GetCompilation(Document document)
    {
        var compilation = await document.Project.GetCompilationAsync();
        if (compilation == null)
        {
            throw new("Failed to get compilation");
        }

        var errors = compilation
            .GetDiagnostics()
            .Where(_ => _.Severity == DiagnosticSeverity.Error)
            .ToList();
        if (errors.Count > 0)
        {
            throw new($"Source has compile errors:{Environment.NewLine}{string.Join(Environment.NewLine, errors)}");
        }

        return compilation;
    }

    public static async Task<List<Diagnostic>> GetAnalyzerDiagnostics(Document document)
    {
        var compilation = await GetCompilation(document);
        var diagnostics = await compilation
            .WithAnalyzers([new OptionsArgumentAnalyzer()])
            .GetAnalyzerDiagnosticsAsync();
        return diagnostics
            .OrderBy(_ => _.Location.SourceSpan.Start)
            .ToList();
    }

    public static async Task<List<Diagnostic>> GetAnalyzerDiagnostics(string source, bool includeVerifyPlaywright = true) =>
        await GetAnalyzerDiagnostics(CreateDocument(source, includeVerifyPlaywright));
}
