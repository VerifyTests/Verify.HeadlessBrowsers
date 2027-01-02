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

    static BrowserNewPageOptions smallPage = new()
    {
        ViewportSize = new()
        {
            Width = 320,
            Height = 180
        }
    };

    [Test]
    public async Task RecordVideo()
    {
        var page = await browser.NewPageAsync(smallPage);

        #region RecordVideo

        await page.GotoAsync("http://localhost:5000/Menu");
        await Verify(page)
            .RecordVideo(async () =>
            {
                await page.ClickAsync("#toggle");
                await Expect(page.Locator("#menu")).ToHaveTextAsync("open");
            });

        #endregion
    }

    [Test]
    public async Task RecordVideoOptions()
    {
        var page = await browser.NewPageAsync(smallPage);
        await page.GotoAsync("http://localhost:5000/Menu");
        var menu = page.Locator("#menu");

        #region RecordVideoOptions

        await Verify(menu)
            .RecordVideo(
                async () =>
                {
                    await page.ClickAsync("#toggle");
                    await Expect(menu).ToHaveTextAsync("open");
                },
                fps: 10,
                size: new()
                {
                    Width = 160,
                    Height = 90
                });

        #endregion
    }

    [Test]
    public async Task RecordVideoElement()
    {
        var page = await browser.NewPageAsync(smallPage);
        await page.GotoAsync("http://localhost:5000/Menu");
        var element = await page.QuerySelectorAsync("#menu");
        await Verify(element!)
            .RecordVideo(async () =>
            {
                await page.ClickAsync("#toggle");
                await Expect(page.Locator("#menu")).ToHaveTextAsync("open");
            });
    }

    // The end state does not match the verified files, so the video is out of date
    [Test]
    public async Task RecordVideoReplacedWithScreenshot()
    {
        using var directory = new TempDirectory();
        var page = await browser.NewPageAsync(smallPage);
        await page.GotoAsync("http://localhost:5000/Menu");

        async Task<List<string>> Received(string background)
        {
            var settings = new VerifySettings();
            settings.UseDirectory(directory);
            settings.UseFileName("video");
            settings.DisableDiff();
            settings.DisableRequireUniquePrefix();
            settings.RecordVideo(() => page.EvaluateAsync($"() => {{ document.adoptedStyleSheets[0].replaceSync('body {{ background: {background} }}'); }}"));
            try
            {
                await Verify(page, settings);
            }
            catch (Exception exception) when (exception.GetType().Name == "VerifyException")
            {
            }

            return Directory
                .EnumerateFiles(directory, "*.received.*")
                .Select(_ => Path.GetFileName(_))
                .Order()
                .ToList();
        }

        // A stylesheet that is not in the html, so only the screenshot can differ
        await page.EvaluateAsync("() => { document.adoptedStyleSheets = [new CSSStyleSheet()]; }");

        await Assert.That(await Received("white"))
            .IsEquivalentTo(["video.received.html", "video.received.png", "video.received.webm"]);
        foreach (var file in Directory.EnumerateFiles(directory))
        {
            File.Move(file, file.Replace(".received.", ".verified."));
        }

        await Assert.That(await Received("white")).IsEmpty();
        await Assert.That(await Received("black"))
            .IsEquivalentTo(["video.received.png", "video.received.webm"]);
    }

    [Test]
    public async Task CaptureFrames()
    {
        var page = await browser.NewPageAsync(smallPage);

        #region CaptureFrames

        // Time has to be paused before the page loads
        await page.Clock.PauseAtAsync("2000-01-01");
        await page.GotoAsync("http://localhost:5000/Menu");
        await Verify(page)
            .CaptureFrames(
                count: 5,
                interval: 100,
                action: () => page.ClickAsync("#toggle"));

        #endregion
    }

    [Test]
    public async Task CaptureFramesLocator()
    {
        var page = await browser.NewPageAsync(smallPage);
        await page.Clock.PauseAtAsync("2000-01-01");
        await page.GotoAsync("http://localhost:5000/Menu");

        #region CaptureFramesLocator

        await Verify(page.Locator("#menu"))
            .CaptureFrames(
                count: 3,
                interval: 200,
                action: () => page.ClickAsync("#toggle"))
            .LocatorScreenshotOptions(
                type: ScreenshotType.Jpeg,
                screenshotOnly: true);

        #endregion
    }

    // Each box moves 100px to the right, by the different ways a page can be animated
    [Test]
    public async Task CaptureFramesAnimationKinds()
    {
        const string style =
            """
            <style>
              body { margin: 0; }
              div, iframe { display: block; width: 20px; height: 20px; margin: 4px; border: 0; background: tomato; }
              iframe { width: 200px; background: lightgray; }
              @keyframes move { to { transform: translateX(100px); } }
            </style>
            """;
        var page = await browser.NewPageAsync(smallPage);
        await page.Clock.PauseAtAsync("2000-01-01");
        await page.SetContentAsync(
            $$"""
              {{style}}
              <div id="infinite" style="animation: move 400ms linear infinite"></div>
              <div id="transition" style="transition: transform 400ms linear"></div>
              <div id="script"></div>
              <div id="frame"></div>
              <div id="brief" style="transition: transform 1ms linear"></div>
              <div id="chained" style="transition: transform 400ms linear"></div>
              <div id="shadow" style="background: none"></div>
              <iframe srcdoc='{{style}}<body><div style="margin: 0; animation: move 400ms linear infinite"></div>'></iframe>
              <script>
                const get = id => document.getElementById(id);
                get('brief').addEventListener('transitionend', () => get('chained').style.transform = 'translateX(100px)');
                get('shadow').attachShadow({mode: 'open'}).innerHTML =
                  '{{style.Replace("\n", "")}}<div style="margin: 0; animation: move 400ms linear infinite"></div>';
                function start() {
                  get('transition').style.transform = 'translateX(100px)';
                  get('script').animate([{}, {transform: 'translateX(100px)'}], {duration: 400, fill: 'forwards'});
                  get('brief').style.transform = 'translateX(100px)';
                  const begin = performance.now();
                  const draw = () => {
                    const progress = Math.min(1, (performance.now() - begin) / 400);
                    get('frame').style.transform = `translateX(${progress * 100}px)`;
                    if (progress < 1) {
                      requestAnimationFrame(draw);
                    }
                  };
                  draw();
                }
              </script>
              """);
        await Verify(page)
            .CaptureFrames(
                count: 3,
                interval: 100,
                action: () => page.EvaluateAsync("() => start()"))
            .PageScreenshotOptions(fullPage: true, screenshotOnly: true)
            // The boxes are the same on any machine, and the tolerance of the other tests would hide one out of place
            .ImageMagickComparer(.001);
    }

    [Test]
    public async Task CaptureFramesClockNotPaused()
    {
        var page = await browser.NewPageAsync(smallPage);
        await page.GotoAsync("http://localhost:5000/Menu");
        var exception = await Assert.That(
                async () => await Verify(page)
                    .CaptureFrames(count: 2, interval: 100))
            .Throws<Exception>();
        await Assert.That(exception!.Message).Contains("requires the clock of the page to be paused");
    }

    [Test]
    public async Task CaptureFramesWithRecordVideo()
    {
        var page = await browser.NewPageAsync(smallPage);
        await page.GotoAsync("http://localhost:5000/Menu");
        var exception = await Assert.That(
                async () => await Verify(page)
                    .CaptureFrames(count: 2, interval: 100)
                    .RecordVideo(() => Task.CompletedTask))
            .Throws<Exception>();
        await Assert.That(exception!.Message).Contains("cannot be used together");
    }

    [After(Class)]
    public static async Task DisposeAsync()
    {
        await browser.DisposeAsync();
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        playwright?.Dispose();
    }
}
