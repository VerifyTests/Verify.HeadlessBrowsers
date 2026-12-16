public class OptionsArgumentAnalyzerTests
{
    [Test]
    public async Task ImplicitNew()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             await page.WaitForFunctionAsync(
                                 "() => true",
                                 null,
                                 new() {Timeout = 10_000});
                         }
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
        var diagnostic = diagnostics[0];
        await Assert.That(diagnostic.Id).IsEqualTo("VPW001");
        await Assert.That(diagnostic.GetMessage()).IsEqualTo("'PageWaitForFunctionOptions' can be replaced with named arguments");
        var location = diagnostic.Location;
        await Assert.That((await location.SourceTree!.GetTextAsync()).ToString(location.SourceSpan)).IsEqualTo("new() {Timeout = 10_000}");
    }

    [Test]
    public async Task ExplicitNew()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page) =>
                             await page.GotoAsync("http://localhost", new PageGotoOptions {Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(diagnostics[0].Id).IsEqualTo("VPW001");
    }

    // A call after ?. is a binding: .GotoAsync means nothing outside its conditional access, and binding
    // the rewritten call on its own threw inside Roslyn, which surfaced as AD0001 in the consumer's build
    [Test]
    [Arguments("page?.GotoAsync(\"http://localhost\", new PageGotoOptions {Timeout = 1000})")]
    [Arguments("holder?.Page.GotoAsync(\"http://localhost\", new PageGotoOptions {Timeout = 1000})")]
    [Arguments("holder?.Page?.GotoAsync(\"http://localhost\", new PageGotoOptions {Timeout = 1000})")]
    [Arguments("holder?.Pages[0]!.GotoAsync(\"http://localhost\", new PageGotoOptions {Timeout = 1000})")]
    [Arguments("pages?[0].GotoAsync(\"http://localhost\", new PageGotoOptions {Timeout = 1000})")]
    [Arguments("page?.GotoAsync(\"http://localhost\", new PageGotoOptions {Timeout = 1000}).ContinueWith(_ => 1)")]
    public async Task ConditionalAccess(string call)
    {
        var source = $$"""
                       using System.Threading.Tasks;
                       using Microsoft.Playwright;

                       public class Holder
                       {
                           public IPage Page { get; } = null!;
                           public IPage?[] Pages { get; } = [];
                       }

                       public class Target
                       {
                           public Task? Run(IPage? page, Holder? holder, IPage[]? pages) =>
                               {{call}};
                       }
                       """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics.Select(_ => _.Id)).IsEquivalentTo(["VPW001"]);
        var location = diagnostics[0].Location;
        await Assert.That((await location.SourceTree!.GetTextAsync()).ToString(location.SourceSpan)).IsEqualTo("new PageGotoOptions {Timeout = 1000}");
    }

    [Test]
    public async Task NamedOptionsArgument()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page) =>
                             await page.WaitForFunctionAsync("() => true", options: new() {Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
    }

    [Test]
    public async Task MultipleOptions()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(ILocator locator) =>
                             await locator.ClickAsync(
                                 new()
                                 {
                                     Button = MouseButton.Right,
                                     ClickCount = 2,
                                     Modifiers = [KeyboardModifier.Shift]
                                 });
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
    }

    [Test]
    public async Task Assertion()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;
                     using static Microsoft.Playwright.Assertions;

                     public class Target
                     {
                         public async Task Run(ILocator locator) =>
                             await Expect(locator).ToBeVisibleAsync(new() {Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(diagnostics[0].GetMessage()).IsEqualTo("'LocatorAssertionsToBeVisibleOptions' can be replaced with named arguments");
    }

    [Test]
    public async Task SynchronousMethod()
    {
        var source = """
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public ILocator Run(IPage page) =>
                             page.GetByRole(AriaRole.Checkbox, new() {Checked = true, Name = "Agree"});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
    }

    [Test]
    public async Task GenericMethod()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public Task<int> Run(IPage page) =>
                             page.EvalOnSelectorAsync<int>("#id", "e => 1", null, new() {Strict = true});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
    }

    [Test]
    public async Task NestedInsideAnotherOptionsArgument()
    {
        var source = """
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public ILocator Run(IPage page) =>
                             page.Locator(
                                 "div",
                                 new() {Has = page.GetByRole(AriaRole.Button, new() {Name = "Save"})});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics.Count).IsEqualTo(2);
    }

    [Test]
    public async Task NoDiagnostic_OptionsVariable()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             var options = new PageGotoOptions {Timeout = 1000};
                             await page.GotoAsync("http://localhost", options);
                         }
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_EmptyInitializer()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             await page.GotoAsync("http://localhost", new());
                             await page.GotoAsync("http://localhost", new() { });
                         }
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_CopyConstructor()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page, PageGotoOptions defaults) =>
                             await page.GotoAsync("http://localhost", new(defaults) {Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_ObsoleteOption()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(ILocator locator) =>
                             await locator.ClickAsync(new() {NoWaitAfter = true, Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_ObsoleteMethod()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page) =>
                             await page.TypeAsync("#id", "text", new() {Delay = 10});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_NestedInitializer()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(ILocator locator) =>
                             await locator.ClickAsync(new() {Position = {X = 1, Y = 2}});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_WithoutVerifyPlaywright()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page) =>
                             await page.GotoAsync("http://localhost", new() {Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source, includeVerifyPlaywright: false);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_NonPlaywrightOptions()
    {
        var source = """
                     public class WidgetOptions
                     {
                         public float? Timeout { get; set; }
                     }

                     public class Widget
                     {
                         public void Open(WidgetOptions? options = null)
                         {
                         }
                     }

                     public class Target
                     {
                         public void Run(Widget widget) =>
                             widget.Open(new() {Timeout = 1000});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_ExtensionCall()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page) =>
                             await page.GotoAsync("http://localhost", timeout: 1000);
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task VerifySettingsTask()
    {
        var source = """
                     using Microsoft.Playwright;
                     using VerifyTests;

                     public class Target
                     {
                         public SettingsTask Run(SettingsTask task) =>
                             task.PageScreenshotOptions(new() {Quality = 50, Type = ScreenshotType.Jpeg}, screenshotOnly: true);
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).HasSingleItem();
        await Assert.That(diagnostics[0].GetMessage()).IsEqualTo("'PageScreenshotOptions' can be replaced with named arguments");
    }

    [Test]
    public async Task VerifySettings()
    {
        var source = """
                     using Microsoft.Playwright;
                     using VerifyTests;

                     public class Target
                     {
                         public void Run(VerifySettings settings)
                         {
                             settings.PageLoadState(LoadState.Load, new() {Timeout = 1000});
                             settings.ElementScreenshotOptions(new ElementHandleScreenshotOptions {Type = ScreenshotType.Jpeg});
                             settings.LocatorScreenshotOptions(new() {Quality = 50});
                         }
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics.Count).IsEqualTo(3);
    }

    [Test]
    public async Task NoDiagnostic_VerifyPath()
    {
        var source = """
                     using Microsoft.Playwright;
                     using VerifyTests;

                     public class Target
                     {
                         public SettingsTask Run(SettingsTask task) =>
                             task.PageScreenshotOptions(new() {Path = "screenshot.png"});
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }

    [Test]
    public async Task NoDiagnostic_VerifyWithoutOptions()
    {
        var source = """
                     using Microsoft.Playwright;
                     using VerifyTests;

                     public class Target
                     {
                         public SettingsTask Run(SettingsTask task) =>
                             task
                                 .PageLoadState(null)
                                 .PageScreenshotOptions(quality: 50, type: ScreenshotType.Jpeg);
                     }
                     """;

        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(source);
        await Assert.That(diagnostics).IsEmpty();
    }
}
