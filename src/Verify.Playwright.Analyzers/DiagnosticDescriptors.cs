public static class DiagnosticDescriptors
{
    public static readonly DiagnosticDescriptor VPW001 = new(
        id: "VPW001",
        title: "Use named arguments instead of a Playwright options object",
        messageFormat: "'{0}' can be replaced with named arguments",
        category: "Usage",
        defaultSeverity: DiagnosticSeverity.Info,
        isEnabledByDefault: true,
        description: "Verify.Playwright adds an overload for each Playwright method whose last parameter is an options object, and for its own settings methods that take one (such as PageScreenshotOptions and PageLoadState). The overload takes each option as an optional parameter, so 'new() {Timeout = 10_000}' can be written as 'timeout: 10_000'.",
        helpLinkUri: "https://github.com/VerifyTests/Verify.HeadlessBrowsers#options-as-named-arguments");
}
