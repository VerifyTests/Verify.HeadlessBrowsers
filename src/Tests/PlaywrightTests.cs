using Microsoft.Playwright;
using VerifyTests.AngleSharp;
using VerifyTestsPlaywright;
using static Microsoft.Playwright.Assertions;

public class PlaywrightTests
{
    static IBrowser browser = null!;
    static IPlaywright playwright = null!;

    [Before(Class)]
    public static async Task Initialize()
    {
        #region PlaywrightBuild

        // wait for target server to start
        await SocketWaiter.Wait(port: 5000);

        playwright = await Playwright.CreateAsync();
        browser = await playwright.Chromium.LaunchAsync();

        #endregion
    }

    [Test]
    public async Task PageUsage()
    {
        #region PlaywrightPageUsage

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        await Verify(page);

        #endregion
    }

    [Test]
    public async Task UsageWithAngleSharp()
    {
        #region UsageWithAngleSharp

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        await Verify(page)
            .PrettyPrintHtml();

        #endregion
    }

    [Test]
    public async Task PageScreenshotOptions()
    {
        #region PageScreenshotOptions

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        await Verify(page)
            .PageScreenshotOptions(
                quality: 50,
                type: ScreenshotType.Jpeg);

        #endregion
    }

    // The overload that takes an options object
    [Test]
    public async Task PageScreenshotOptionsObject()
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        await Verify(page)
            .PageScreenshotOptions(
                new()
                {
                    Quality = 50,
                    Type = ScreenshotType.Jpeg
                });
    }

    [Test]
    public async Task PageScreenshotOptionsOnly()
    {
        #region PageScreenshotOnlyOptions

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        await Verify(page)
            .PageScreenshotOptions(
                quality: 50,
                type: ScreenshotType.Jpeg,
                screenshotOnly: true);

        #endregion
    }

    // A fetch that is never answered, so the page never reaches NetworkIdle.
    static async Task<IPage> NeverIdlePage()
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        await page.RouteAsync("**/never", _ => Task.CompletedTask);
        await page.EvaluateAsync("() => { fetch('/never'); }");
        return page;
    }

    [Test]
    public async Task PageLoadState()
    {
        var page = await NeverIdlePage();

        #region PageLoadState

        await Verify(page)
            .PageLoadState(
                LoadState.Load,
                timeout: 10000);

        #endregion
    }

    [Test]
    public async Task PageLoadStateSkip()
    {
        var page = await NeverIdlePage();

        #region PageLoadStateSkip

        await Verify(page)
            .PageLoadState(null);

        #endregion
    }

    [Test]
    public async Task PageLoadStateTimeout()
    {
        var page = await NeverIdlePage();

        await Assert.That(
                async () => await Verify(page)
                    .PageLoadState(
                        LoadState.NetworkIdle,
                        new()
                        {
                            Timeout = 1000
                        }))
            .Throws<TimeoutException>();
    }

    [Test]
    public async Task ElementUsage()
    {
        #region PlaywrightElementUsage

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = await page.QuerySelectorAsync("#someId");
        await Verify(element!);

        #endregion
    }

    [Test]
    public async Task LocatorUsage()
    {
        #region PlaywrightLocatorUsage

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = page.Locator("#someId");
        await Verify(element);

        #endregion
    }

    [Test]
    public async Task ElementScreenshotOptions()
    {
        #region ElementScreenshotOptions

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = await page.QuerySelectorAsync("#someId");
        await Verify(element!)
            .ElementScreenshotOptions(
                quality: 50,
                type: ScreenshotType.Jpeg);

        #endregion
    }

    // The overload that takes an options object
    [Test]
    public async Task ElementScreenshotOptionsObject()
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = await page.QuerySelectorAsync("#someId");
        await Verify(element!)
            .ElementScreenshotOptions(
                new()
                {
                    Quality = 50,
                    Type = ScreenshotType.Jpeg
                });
    }

    [Test]
    public async Task ElementScreenshotOptionsOnly()
    {
        #region ElementScreenshotOptions

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = await page.QuerySelectorAsync("#someId");
        await Verify(element!)
            .ElementScreenshotOptions(
                quality: 50,
                type: ScreenshotType.Jpeg,
                screenshotOnly: true);

        #endregion
    }

    [Test]
    public async Task OptionsAsNamedArguments()
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");

        #region OptionsAsNamedArguments

        await page.WaitForFunctionAsync(
            "() => document.title === 'The Title'",
            timeout: 10_000);

        var button = page.GetByRole(AriaRole.Button, name: "Learn more");
        await Expect(button).ToBeVisibleAsync(timeout: 10_000);
        await button.ClickAsync(timeout: 10_000);

        #endregion
    }

    [Test]
    public async Task LocatorScreenshotOptions()
    {
        #region LocatorScreenshotOptions

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = page.Locator("#someId");
        await Verify(element)
            .LocatorScreenshotOptions(
                quality: 50,
                type: ScreenshotType.Jpeg);

        #endregion
    }

    // The overload that takes an options object
    [Test]
    public async Task LocatorScreenshotOptionsObject()
    {
        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = page.Locator("#someId");
        await Verify(element)
            .LocatorScreenshotOptions(
                new()
                {
                    Quality = 50,
                    Type = ScreenshotType.Jpeg
                });
    }

    [Test]
    public async Task LocatorScreenshotOptionsOnly()
    {
        #region LocatorScreenshotOnlyOptions

        var page = await browser.NewPageAsync();
        await page.GotoAsync("http://localhost:5000");
        var element = page.Locator("#someId");
        await Verify(element)
            .LocatorScreenshotOptions(
                quality: 50,
                type: ScreenshotType.Jpeg,
                screenshotOnly: true);

        #endregion
    }

    [After(Class)]
    public static async Task DisposeAsync()
    {
        await browser.DisposeAsync();
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        playwright?.Dispose();
    }
}
