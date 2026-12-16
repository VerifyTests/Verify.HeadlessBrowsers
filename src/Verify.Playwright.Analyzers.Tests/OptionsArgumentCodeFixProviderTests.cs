public class OptionsArgumentCodeFixProviderTests
{
    [Test]
    public async Task SingleOption()
    {
        var source = """"
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             await page.WaitForFunctionAsync(
                                 """
                                 () => document.documentElement.dataset.theme === 'dark' &&
                                       localStorage.getItem('theme') === 'dark'
                                 """,
                                 null,
                                 new() {Timeout = 10_000});
                         }
                     }
                     """";

        await Verify(await ApplyCodeFix(source));
    }

    [Test]
    public async Task MultilineInitializer()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             await page.ScreenshotAsync(
                                 new()
                                 {
                                     Quality = 50,
                                     Type = ScreenshotType.Jpeg,
                                     FullPage = true
                                 });
                         }
                     }
                     """;

        await Verify(await ApplyCodeFix(source));
    }

    [Test]
    public async Task InlineArguments()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(ILocator locator)
                         {
                             await locator.ClickAsync(new() {Button = MouseButton.Right, ClickCount = 2});
                         }
                     }
                     """;

        await Verify(await ApplyCodeFix(source))
            .Snapshot(
                """
                using System.Threading.Tasks;
                using Microsoft.Playwright;

                public class Target
                {
                    public async Task Run(ILocator locator)
                    {
                        await locator.ClickAsync(button: MouseButton.Right, clickCount: 2);
                    }
                }
                """);
    }

    [Test]
    public async Task InitializerOnFollowingLines()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             await page.GotoAsync("http://localhost", new()
                             {
                                 Timeout = 1000,
                                 WaitUntil = WaitUntilState.DOMContentLoaded
                             });
                         }
                     }
                     """;

        await Verify(await ApplyCodeFix(source))
            .Snapshot(
                """
                using System.Threading.Tasks;
                using Microsoft.Playwright;

                public class Target
                {
                    public async Task Run(IPage page)
                    {
                        await page.GotoAsync("http://localhost", timeout: 1000, waitUntil: WaitUntilState.DOMContentLoaded);
                    }
                }
                """);
    }

    // The call keeps its ?. : only its arguments change
    [Test]
    public async Task ConditionalAccess()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public Task? Run(IPage? page) =>
                             page?.GotoAsync("http://localhost", new PageGotoOptions {Timeout = 1000});
                     }
                     """;

        await Verify(await ApplyCodeFix(source))
            .Snapshot(
                """
                using System.Threading.Tasks;
                using Microsoft.Playwright;

                public class Target
                {
                    public Task? Run(IPage? page) =>
                        page?.GotoAsync("http://localhost", timeout: 1000);
                }
                """);
    }

    [Test]
    public async Task NamedOptionsArgument()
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
                                 options: new PageWaitForFunctionOptions
                                 {
                                     PollingInterval = 100,
                                     Timeout = 1000
                                 });
                         }
                     }
                     """;

        await Verify(await ApplyCodeFix(source));
    }

    [Test]
    public async Task KeywordParameter()
    {
        var source = """
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public ILocator Run(IPage page) =>
                             page.GetByRole(AriaRole.Checkbox, new() {Checked = true, Name = "Agree"});
                     }
                     """;

        await Verify(await ApplyCodeFix(source))
            .Snapshot(
                """
                using Microsoft.Playwright;

                public class Target
                {
                    public ILocator Run(IPage page) =>
                        page.GetByRole(AriaRole.Checkbox, @checked: true, name: "Agree");
                }
                """);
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
                         public async Task Run(ILocator locator)
                         {
                             await Expect(locator).ToHaveTextAsync(
                                 "Saved",
                                 new()
                                 {
                                     IgnoreCase = true,
                                     Timeout = 1000
                                 });
                         }
                     }
                     """;

        await Verify(await ApplyCodeFix(source));
    }

    [Test]
    public async Task LambdaOption()
    {
        var source = """
                     using System.Threading.Tasks;
                     using Microsoft.Playwright;

                     public class Target
                     {
                         public async Task Run(IPage page)
                         {
                             await page.WaitForConsoleMessageAsync(
                                 new()
                                 {
                                     Predicate = message =>
                                     {
                                         return message.Text == "ready";
                                     },
                                     Timeout = 1000
                                 });
                         }
                     }
                     """;

        await Verify(await ApplyCodeFix(source));
    }

    [Test]
    public async Task VerifyScreenshotOptions()
    {
        var source = """
                     using Microsoft.Playwright;
                     using VerifyTests;

                     public class Target
                     {
                         public SettingsTask Run(SettingsTask task) =>
                             task
                                 .PageScreenshotOptions(
                                     new()
                                     {
                                         Quality = 50,
                                         Type = ScreenshotType.Jpeg
                                     },
                                     screenshotOnly: true);
                     }
                     """;

        await Verify(await ApplyCodeFix(source));
    }

    [Test]
    public async Task VerifyPageLoadState()
    {
        var source = """
                     using Microsoft.Playwright;
                     using VerifyTests;

                     public class Target
                     {
                         public SettingsTask Run(SettingsTask task) =>
                             task.PageLoadState(LoadState.Load, new() {Timeout = 10000});
                     }
                     """;

        await Verify(await ApplyCodeFix(source))
            .Snapshot(
                """
                using Microsoft.Playwright;
                using VerifyTests;

                public class Target
                {
                    public SettingsTask Run(SettingsTask task) =>
                        task.PageLoadState(LoadState.Load, timeout: 10000);
                }
                """);
    }

    // Applies the first VPW001 fix, then checks the result compiles and has nothing left to fix
    static async Task<string> ApplyCodeFix(string source)
    {
        var document = TestCompilation.CreateDocument(source);
        var diagnostics = await TestCompilation.GetAnalyzerDiagnostics(document);
        var diagnostic = diagnostics.FirstOrDefault(_ => _.Id == "VPW001");
        if (diagnostic == null)
        {
            throw new("No VPW001 diagnostic found");
        }

        var codeFixProvider = new OptionsArgumentCodeFixProvider();
        var actions = new List<CodeAction>();
        var context = new CodeFixContext(
            document,
            diagnostic,
            (action, _) => actions.Add(action),
            default);

        await codeFixProvider.RegisterCodeFixesAsync(context);

        if (actions.Count == 0)
        {
            throw new($"No code fixes were registered. Diagnostic: {diagnostic}");
        }

        var operations = await actions[0].GetOperationsAsync(default);
        var operation = operations.OfType<ApplyChangesOperation>().FirstOrDefault();
        if (operation == null)
        {
            throw new($"No ApplyChangesOperation found. Operations: {string.Join(", ", operations.Select(_ => _.GetType().Name))}");
        }

        var changedDocument = operation.ChangedSolution.GetDocument(document.Id);
        if (changedDocument == null)
        {
            throw new("Failed to get changed document");
        }

        var remaining = await TestCompilation.GetAnalyzerDiagnostics(changedDocument);
        if (remaining.Count > 0)
        {
            throw new($"Diagnostics remain after the fix: {string.Join(", ", remaining)}");
        }

        var root = await changedDocument.GetSyntaxRootAsync();
        return root!.ToFullString();
    }
}
