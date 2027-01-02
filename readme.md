# <img src="/src/icon.png" height="30px"> Verify Headless Browsers

[![Discussions](https://img.shields.io/badge/Verify-Discussions-yellow?svg=true&label=)](https://github.com/orgs/VerifyTests/discussions)
[![Build status](https://github.com/VerifyTests/Verify.HeadlessBrowsers/actions/workflows/build.yml/badge.svg)](https://github.com/VerifyTests/Verify.HeadlessBrowsers/actions/workflows/build.yml)
[![NuGet Status](https://img.shields.io/nuget/v/Verify.Playwright.svg?label=Verify.Playwright)](https://www.nuget.org/packages/Verify.Playwright/)
[![NuGet Status](https://img.shields.io/nuget/v/Verify.Puppeteer.svg?label=Verify.Puppeteer)](https://www.nuget.org/packages/Verify.Puppeteer/)
[![NuGet Status](https://img.shields.io/nuget/v/Verify.Selenium.svg?label=Verify.Selenium)](https://www.nuget.org/packages/Verify.Selenium/)

Extends [Verify](https://github.com/VerifyTests/Verify) to allow verification of Web UIs using headless browsers.<!-- singleLineInclude: intro. path: /docs/intro.include.md -->

**See [Milestones](../../milestones?state=closed) for release notes.**


## Sponsors


<!-- include: sponsors. path: /docs/sponsors.include.md -->
### Entity Framework Extensions

[Entity Framework Extensions](https://entityframework-extensions.net/?utm_source=simoncropp&utm_medium=Verify.HeadlessBrowsers) is a major sponsor and is proud to contribute to the development this project.

[![Entity Framework Extensions](https://raw.githubusercontent.com/VerifyTests/Verify.HeadlessBrowsers/refs/heads/main/docs/zzz.png)](https://entityframework-extensions.net/?utm_source=simoncropp&utm_medium=Verify.HeadlessBrowsers)


### Developed using JetBrains IDEs

[![JetBrains logo.](https://raw.githubusercontent.com/VerifyTests/Verify.HeadlessBrowsers/main/docs/jetbrains.png)](https://jb.gg/OpenSourceSupport)<!-- endInclude -->


## NuGet

 * https://nuget.org/packages/Verify.Playwright
 * https://nuget.org/packages/Verify.Puppeteer
 * https://nuget.org/packages/Verify.Selenium


## Playwright Usage

Verification of Web UIs via [Playwright](https://github.com/microsoft/playwright-sharp).


### Enable

Enable VerifyPlaywright once at assembly load time:

<!-- snippet: PlaywrightEnable -->
<a id='snippet-PlaywrightEnable'></a>
```cs
[ModuleInitializer]
public static void InitPlaywright() =>
    VerifyPlaywright.Initialize(installPlaywright: true);
```
<sup><a href='/src/Tests/ModuleInitializer.cs#L11-L17' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightEnable' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Instantiate browser

<!-- snippet: PlaywrightBuild -->
<a id='snippet-PlaywrightBuild'></a>
```cs
// wait for target server to start
await SocketWaiter.Wait(port: 5000);

playwright = await Playwright.CreateAsync();
browser = await playwright.Chromium.LaunchAsync();
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L14-L22' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightBuild' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Page test

The current page state can be verified as follows:

<!-- snippet: PlaywrightPageUsage -->
<a id='snippet-PlaywrightPageUsage'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
await Verify(page);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L28-L34' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightPageUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: PlaywrightTests.PageUsage.verified.html -->
<a id='snippet-PlaywrightTests.PageUsage.verified.html'></a>
```html
<!DOCTYPE html><html lang="en"><head>
  <meta charset="utf-8">
  <title>The Title</title>
  <link href="https://getbootstrap.com/docs/4.0/dist/css/bootstrap.min.css" rel="stylesheet">
</head>
<body>
  <div class="jumbotron">
    <h1 class="display-4">The Awareness Of Relative Idealism</h1>
    <p class="lead">
      One hears it stated that a factor within the logical radical priority embodies the
      key principles behind the best practice marginalised certification project. The
      logical prevalent remediation makes this disconcertingly inevitable, but it is
      more likely that a metonymic reconstruction of the falsifiable religious baseline
      stimulates the discipline of resource planning and generally represses the linear
      constraints and the key business objectives.
    </p>
    <a id="someId" class="btn btn-primary btn-lg" href="#" role="button">Learn more</a>
  </div>

</body></html>
```
<sup><a href='/src/Tests/PlaywrightTests.PageUsage.verified.html#L1-L20' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightTests.PageUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[PlaywrightTests.PageUsage.01.verified.png](/src/Tests/PlaywrightTests.PageUsage.verified.png):

<img src="/src/Tests/PlaywrightTests.PageUsage.verified.png" width="400px">


#### PageScreenshotOptions

Each [PageScreenshotOptions](https://playwright.dev/dotnet/docs/api/class-page#page-screenshot) option is an optional parameter. `Path` is not supported, since Verify captures the screenshot itself. An overload that takes a `PageScreenshotOptions` instance also exists.

<!-- snippet: PageScreenshotOptions -->
<a id='snippet-PageScreenshotOptions'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
await Verify(page)
    .PageScreenshotOptions(
        quality: 50,
        type: ScreenshotType.Jpeg);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L53-L62' title='Snippet source file'>snippet source</a> | <a href='#snippet-PageScreenshotOptions' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


#### Page screenshot only option

Passing true to `screenshotOnly` will avoid producing HTML, instead only producing the Page image

<!-- snippet: PageScreenshotOnlyOptions -->
<a id='snippet-PageScreenshotOnlyOptions'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
await Verify(page)
    .PageScreenshotOptions(
        quality: 50,
        type: ScreenshotType.Jpeg,
        screenshotOnly: true);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L83-L93' title='Snippet source file'>snippet source</a> | <a href='#snippet-PageScreenshotOnlyOptions' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


#### PageLoadState

Before capturing a page, Verify waits for it to reach `LoadState.NetworkIdle`, with Playwright's default timeout. A page that never stops making requests (polling, a long-lived connection, a request that never completes) times out there. `PageLoadState` waits for a different load state, or with a different timeout, instead:

<!-- snippet: PageLoadState -->
<a id='snippet-PageLoadState'></a>
```cs
await Verify(page)
    .PageLoadState(
        LoadState.Load,
        timeout: 10000);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L111-L118' title='Snippet source file'>snippet source</a> | <a href='#snippet-PageLoadState' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Passing null skips the wait, for a test that has already waited for what it needs:

<!-- snippet: PageLoadStateSkip -->
<a id='snippet-PageLoadStateSkip'></a>
```cs
await Verify(page)
    .PageLoadState(null);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L126-L131' title='Snippet source file'>snippet source</a> | <a href='#snippet-PageLoadStateSkip' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Element test

An element can be verified as follows:

<!-- snippet: PlaywrightElementUsage -->
<a id='snippet-PlaywrightElementUsage'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
var element = await page.QuerySelectorAsync("#someId");
await Verify(element!);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L153-L160' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightElementUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: PlaywrightTests.ElementUsage.verified.html -->
<a id='snippet-PlaywrightTests.ElementUsage.verified.html'></a>
```html
Learn more
```
<sup><a href='/src/Tests/PlaywrightTests.ElementUsage.verified.html#L1-L1' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightTests.ElementUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[PlaywrightTests.ElementUsage.01.verified.png](/src/Tests/PlaywrightTests.ElementUsage.verified.png):

<img src="/src/Tests/PlaywrightTests.ElementUsage.verified.png">


#### ElementScreenshotOptions

Takes the `ElementHandleScreenshotOptions` options as optional parameters, the same as [PageScreenshotOptions](#pagescreenshotoptions).

<!-- snippet: ElementScreenshotOptions -->
<a id='snippet-ElementScreenshotOptions'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
var element = await page.QuerySelectorAsync("#someId");
await Verify(element!)
    .ElementScreenshotOptions(
        quality: 50,
        type: ScreenshotType.Jpeg);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L179-L189' title='Snippet source file'>snippet source</a> | <a href='#snippet-ElementScreenshotOptions' title='Start of snippet'>anchor</a></sup>
<a id='snippet-ElementScreenshotOptions-1'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
var element = await page.QuerySelectorAsync("#someId");
await Verify(element!)
    .ElementScreenshotOptions(
        quality: 50,
        type: ScreenshotType.Jpeg,
        screenshotOnly: true);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L211-L222' title='Snippet source file'>snippet source</a> | <a href='#snippet-ElementScreenshotOptions-1' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Element test using ILocator

An element can be verified as follows:

<!-- snippet: PlaywrightLocatorUsage -->
<a id='snippet-PlaywrightLocatorUsage'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
var element = page.Locator("#someId");
await Verify(element);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L166-L173' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightLocatorUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: PlaywrightTests.LocatorUsage.verified.html -->
<a id='snippet-PlaywrightTests.LocatorUsage.verified.html'></a>
```html
Learn more
```
<sup><a href='/src/Tests/PlaywrightTests.LocatorUsage.verified.html#L1-L1' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightTests.LocatorUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[PlaywrightTests.LocatorUsage.01.verified.png](/src/Tests/PlaywrightTests.LocatorUsage.verified.png):

<img src="/src/Tests/PlaywrightTests.LocatorUsage.verified.png">


#### LocatorScreenshotOptions

Takes the `LocatorScreenshotOptions` options as optional parameters, the same as [PageScreenshotOptions](#pagescreenshotoptions).

<!-- snippet: LocatorScreenshotOptions -->
<a id='snippet-LocatorScreenshotOptions'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
var element = page.Locator("#someId");
await Verify(element)
    .LocatorScreenshotOptions(
        quality: 50,
        type: ScreenshotType.Jpeg);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L247-L257' title='Snippet source file'>snippet source</a> | <a href='#snippet-LocatorScreenshotOptions' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


#### Locator screenshot only option

Passing true to `screenshotOnly` will avoid producing HTML, instead only producing the Locator image

<!-- snippet: LocatorScreenshotOnlyOptions -->
<a id='snippet-LocatorScreenshotOnlyOptions'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
var element = page.Locator("#someId");
await Verify(element)
    .LocatorScreenshotOptions(
        quality: 50,
        type: ScreenshotType.Jpeg,
        screenshotOnly: true);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L279-L290' title='Snippet source file'>snippet source</a> | <a href='#snippet-LocatorScreenshotOnlyOptions' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Video

There are two ways to capture what happens over time. Both apply to a page, an element, or a locator.

|  | `RecordVideo` | `CaptureFrames` |
| --- | --- | --- |
| Produces | A webm, next to the usual html and image | An image per frame, in place of the usual one |
| Time | Real | Stepped between frames |
| A change to only the animation | Is not detected | Fails the verification |
| Use | To show a reviewer what the test did | To verify an animation |


#### RecordVideo

Records a video while an action runs:

<!-- snippet: RecordVideo -->
<a id='snippet-RecordVideo'></a>
```cs
await page.GotoAsync("http://localhost:5000/Menu");
await Verify(page)
    .RecordVideo(async () =>
    {
        await page.ClickAsync("#toggle");
        await Expect(page.Locator("#menu")).ToHaveTextAsync("open");
    });
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L307-L317' title='Snippet source file'>snippet source</a> | <a href='#snippet-RecordVideo' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The result is three files:

 * `PlaywrightTests.RecordVideo.verified.html`
 * `PlaywrightTests.RecordVideo.verified.png`
 * `PlaywrightTests.RecordVideo.verified.webm`

The html and the image are captured once the action has completed, so the action should end by waiting for the page to reach its final state.

The bytes of a video differ on every run, even when nothing on the page has changed, so a video that differs does not fail the verification. Only the html and the image are compared. When either of them differs the video is out of date, and is replaced along with them.

To have that apply to the image as well as the html, the image is not passed to any converter registered for its extension.

The video is always of the whole page, including when verifying an element or a locator. The [Screencast.StartAsync](https://playwright.dev/dotnet/docs/api/class-screencast#screencast-start) options are optional parameters. `Path` is not supported, since Verify stores the video itself.

<!-- snippet: RecordVideoOptions -->
<a id='snippet-RecordVideoOptions'></a>
```cs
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
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L327-L343' title='Snippet source file'>snippet source</a> | <a href='#snippet-RecordVideoOptions' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Recording requires the ffmpeg that Playwright installs along with its browsers.


#### CaptureFrames

Captures an image, moves the time of the page on by an interval (in milliseconds), and repeats:

<!-- snippet: CaptureFrames -->
<a id='snippet-CaptureFrames'></a>
```cs
// Time has to be paused before the page loads
await page.Clock.PauseAtAsync("2000-01-01");
await page.GotoAsync("http://localhost:5000/Menu");
await Verify(page)
    .CaptureFrames(
        count: 5,
        interval: 100,
        action: () => page.ClickAsync("#toggle"));
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L411-L422' title='Snippet source file'>snippet source</a> | <a href='#snippet-CaptureFrames' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The first frame is the page directly after the action, and here the last is 400ms later:

<img src="/src/Tests/PlaywrightTests.CaptureFrames%23frame_0001.verified.png" width="150px"> <img src="/src/Tests/PlaywrightTests.CaptureFrames%23frame_0003.verified.png" width="150px"> <img src="/src/Tests/PlaywrightTests.CaptureFrames%23frame_0005.verified.png" width="150px">

Time stands still while each image is captured, so the frames do not depend on the speed of the machine. For that the [clock](https://playwright.dev/dotnet/docs/clock) of the page has to be paused before the page is loaded, and `CaptureFrames` throws when it is not. Waiting inside the action, for example with `WaitForTimeoutAsync`, does not move time on.

 * CSS animations, CSS transitions, and the Web Animations API are stepped, as is script that uses timers, dates, or `requestAnimationFrame`.
 * Animations that are running before the action are completed first. Those that never complete are returned to their start.
 * With no action, the animations that are already on the page are captured from their start.
 * An animation shorter than the browser takes to render once, about 16ms, can be over before the first frame.
 * Smooth scrolling, `<video>`, animated images, and responses from a server are not controlled by the clock of the page, and can differ between runs.

The screenshot options apply to each frame:

<!-- snippet: CaptureFramesLocator -->
<a id='snippet-CaptureFramesLocator'></a>
```cs
await Verify(page.Locator("#menu"))
    .CaptureFrames(
        count: 3,
        interval: 200,
        action: () => page.ClickAsync("#toggle"))
    .LocatorScreenshotOptions(
        type: ScreenshotType.Jpeg,
        screenshotOnly: true);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L432-L443' title='Snippet source file'>snippet source</a> | <a href='#snippet-CaptureFramesLocator' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Options as named arguments

Many Playwright methods take their options as a final options object:

```cs
await page.WaitForFunctionAsync(
    "() => document.title === 'The Title'",
    null,
    new() {Timeout = 10_000});
```

Verify.Playwright adds an extension method for each of these that takes each option as an optional parameter instead, so the options can be passed as named arguments:

<!-- snippet: OptionsAsNamedArguments -->
<a id='snippet-OptionsAsNamedArguments'></a>
```cs
await page.WaitForFunctionAsync(
    "() => document.title === 'The Title'",
    timeout: 10_000);

var button = page.GetByRole(AriaRole.Button, name: "Learn more");
await Expect(button).ToBeVisibleAsync(timeout: 10_000);
await button.ClickAsync(timeout: 10_000);
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L231-L241' title='Snippet source file'>snippet source</a> | <a href='#snippet-OptionsAsNamedArguments' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

The extension methods are in the `Microsoft.Playwright` namespace, so no extra `using` is needed. They are generated from the Playwright API, and cover every method (on `IPage`, `ILocator`, `IFrame`, `IBrowserContext`, the assertions, and the others) whose last parameter is a Playwright options object. Obsolete methods and obsolete options are skipped.

The Verify.Playwright settings methods follow the same pattern: `PageScreenshotOptions`, `ElementScreenshotOptions`, `LocatorScreenshotOptions`, `PageLoadState` and `RecordVideo` each have an overload that takes the options as optional parameters, alongside the existing overload that takes an options object.


#### VPW001: Use named arguments instead of a Playwright options object

The package includes an analyzer that reports a suggestion for any call, to a Playwright method or a Verify.Playwright settings method, that builds its options object with an object initializer (`new() {...}` or `new PageGotoOptions {...}`), and a code fix that converts it to named arguments. The suggestion is only reported when the converted call compiles. Options held in a variable, or set with a nested initializer, are left as is.

The severity can be changed in `.editorconfig`:

```ini
dotnet_diagnostic.VPW001.severity = warning
```


## Puppeteer Usage

Verification of Web UIs via [Puppeteer](https://github.com/hardkoded/puppeteer-sharp)


### Enable

Enable VerifyPuppeteer once at assembly load time:

<!-- snippet: PuppeteerEnable -->
<a id='snippet-PuppeteerEnable'></a>
```cs
[ModuleInitializer]
public static void InitPuppeteer() =>
    VerifyPuppeteer.Initialize();
```
<sup><a href='/src/Tests/ModuleInitializer.cs#L19-L25' title='Snippet source file'>snippet source</a> | <a href='#snippet-PuppeteerEnable' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Instantiate browser

<!-- snippet: PuppeteerBuild -->
<a id='snippet-PuppeteerBuild'></a>
```cs
// wait for target server to start
await SocketWaiter.Wait(port: 5000);

var fetcher = new BrowserFetcher(SupportedBrowser.Chrome);
await fetcher.DownloadAsync();

browser = await Puppeteer.LaunchAsync(
    new()
    {
        Headless = true
    });
```
<sup><a href='/src/Tests/PuppeteerTests.cs#L12-L26' title='Snippet source file'>snippet source</a> | <a href='#snippet-PuppeteerBuild' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Page test

The current page state can be verified as follows:

<!-- snippet: PuppeteerPageUsage -->
<a id='snippet-PuppeteerPageUsage'></a>
```cs
var page = await browser.NewPageAsync();
page.Viewport.Width = 1024;
page.Viewport.Height = 768;
await page.GoToAsync("http://localhost:5000");
await Verify(page);
```
<sup><a href='/src/Tests/PuppeteerTests.cs#L32-L40' title='Snippet source file'>snippet source</a> | <a href='#snippet-PuppeteerPageUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: PuppeteerTests.PageUsage.verified.html -->
<a id='snippet-PuppeteerTests.PageUsage.verified.html'></a>
```html
<!DOCTYPE html><html lang="en"><head>
  <meta charset="utf-8">
  <title>The Title</title>
  <link href="https://getbootstrap.com/docs/4.0/dist/css/bootstrap.min.css" rel="stylesheet">
</head>
<body>
  <div class="jumbotron">
    <h1 class="display-4">The Awareness Of Relative Idealism</h1>
    <p class="lead">
      One hears it stated that a factor within the logical radical priority embodies the
      key principles behind the best practice marginalised certification project. The
      logical prevalent remediation makes this disconcertingly inevitable, but it is
      more likely that a metonymic reconstruction of the falsifiable religious baseline
      stimulates the discipline of resource planning and generally represses the linear
      constraints and the key business objectives.
    </p>
    <a id="someId" class="btn btn-primary btn-lg" href="#" role="button">Learn more</a>
  </div>

</body></html>
```
<sup><a href='/src/Tests/PuppeteerTests.PageUsage.verified.html#L1-L20' title='Snippet source file'>snippet source</a> | <a href='#snippet-PuppeteerTests.PageUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[PuppeteerTests.PageUsage.01.verified.png](/src/Tests/PuppeteerTests.PageUsage.verified.png):

<img src="/src/Tests/PuppeteerTests.PageUsage.verified.png" width="400px">


### Element test

An element can be verified as follows:

<!-- snippet: PuppeteerElementUsage -->
<a id='snippet-PuppeteerElementUsage'></a>
```cs
var page = await browser.NewPageAsync();
await page.GoToAsync("http://localhost:5000");
var element = await page.QuerySelectorAsync("#someId");
await Verify(element);
```
<sup><a href='/src/Tests/PuppeteerTests.cs#L46-L53' title='Snippet source file'>snippet source</a> | <a href='#snippet-PuppeteerElementUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: PuppeteerTests.ElementUsage.verified.html -->
<a id='snippet-PuppeteerTests.ElementUsage.verified.html'></a>
```html
Learn more
```
<sup><a href='/src/Tests/PuppeteerTests.ElementUsage.verified.html#L1-L1' title='Snippet source file'>snippet source</a> | <a href='#snippet-PuppeteerTests.ElementUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[PuppeteerTests.ElementUsage.01.verified.png](/src/Tests/PuppeteerTests.ElementUsage.verified.png):

<img src="/src/Tests/PuppeteerTests.ElementUsage.verified.png">


## Selenium Usage

Verification of Web UIs via [Selenium](https://www.selenium.dev).


### Enable

Enable VerifySelenium once at assembly load time:

<!-- snippet: SeleniumEnable -->
<a id='snippet-SeleniumEnable'></a>
```cs
[ModuleInitializer]
public static void InitSelenium() =>
    VerifySelenium.Initialize();
```
<sup><a href='/src/Tests/ModuleInitializer.cs#L3-L9' title='Snippet source file'>snippet source</a> | <a href='#snippet-SeleniumEnable' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Instantiate browser

<!-- snippet: SeleniumBuildDriver -->
<a id='snippet-SeleniumBuildDriver'></a>
```cs
// wait for target server to start
await SocketWaiter.Wait(port: 5000);

var options = new ChromeOptions();
options.AddArgument("--no-sandbox");
options.AddArgument("--headless");
driver = new(options);
driver.Manage().Window.Size = new(1024, 768);
await driver.Navigate().GoToUrlAsync("http://localhost:5000");
```
<sup><a href='/src/Tests/SeleniumTests.cs#L15-L27' title='Snippet source file'>snippet source</a> | <a href='#snippet-SeleniumBuildDriver' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->


### Page test

The current page state can be verified as follows:

<!-- snippet: SeleniumPageUsage -->
<a id='snippet-SeleniumPageUsage'></a>
```cs
await Verify(driver);
```
<sup><a href='/src/Tests/SeleniumTests.cs#L34-L38' title='Snippet source file'>snippet source</a> | <a href='#snippet-SeleniumPageUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: SeleniumTests.PageUsage.verified.html -->
<a id='snippet-SeleniumTests.PageUsage.verified.html'></a>
```html
<html lang="en"><head>
  <meta charset="utf-8">
  <title>The Title</title>
  <link href="https://getbootstrap.com/docs/4.0/dist/css/bootstrap.min.css" rel="stylesheet">
</head>
<body>
  <div class="jumbotron">
    <h1 class="display-4">The Awareness Of Relative Idealism</h1>
    <p class="lead">
      One hears it stated that a factor within the logical radical priority embodies the
      key principles behind the best practice marginalised certification project. The
      logical prevalent remediation makes this disconcertingly inevitable, but it is
      more likely that a metonymic reconstruction of the falsifiable religious baseline
      stimulates the discipline of resource planning and generally represses the linear
      constraints and the key business objectives.
    </p>
    <a id="someId" class="btn btn-primary btn-lg" href="#" role="button">Learn more</a>
  </div>

</body></html>
```
<sup><a href='/src/Tests/SeleniumTests.PageUsage.verified.html#L1-L20' title='Snippet source file'>snippet source</a> | <a href='#snippet-SeleniumTests.PageUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[SeleniumTests.PageUsage.01.verified.png](/src/Tests/SeleniumTests.PageUsage.verified.png):

<img src="/src/Tests/SeleniumTests.PageUsage.verified.png" width="400px">


### Element test

An element can be verified as follows:

<!-- snippet: SeleniumElementUsage -->
<a id='snippet-SeleniumElementUsage'></a>
```cs
var element = driver.FindElement(By.Id("someId"));
await Verify(element);
```
<sup><a href='/src/Tests/SeleniumTests.cs#L44-L49' title='Snippet source file'>snippet source</a> | <a href='#snippet-SeleniumElementUsage' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

With the state of the element being rendered as a verified files:

<!-- snippet: SeleniumTests.ElementUsage.verified.html -->
<a id='snippet-SeleniumTests.ElementUsage.verified.html'></a>
```html
<a id="someId" class="btn btn-primary btn-lg" href="#" role="button">Learn more</a>
```
<sup><a href='/src/Tests/SeleniumTests.ElementUsage.verified.html#L1-L1' title='Snippet source file'>snippet source</a> | <a href='#snippet-SeleniumTests.ElementUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

[SeleniumTests.ElementUsage.01.verified.png](/src/Tests/SeleniumTests.ElementUsage.verified.png):

<img src="/src/Tests/SeleniumTests.ElementUsage.verified.png">


## Subpixel text rendering

Chromium antialiases text using LCD subpixel rendering by default. The resulting color fringing is not stable between browser sessions: text on a composited layer falls back to grayscale antialiasing, and layer promotion is opportunistic, so the same page on the same machine can rasterize an element one way in one run of a test suite and another way in the next. The glyphs are identical, so the difference is invisible to a reader, but it fails a screenshot comparison.

Launching the browser with the `--disable-lcd-text` argument renders text in grayscale instead, which is reproducible. For Playwright that is `Args = ["--disable-lcd-text"]` on the launch options; the same argument applies to Puppeteer and to Selenium driving Chrome.

It changes how every glyph is rendered, so existing verified screenshots need to be accepted once after enabling it.


## OS specific rendering

The rendering can vary slightly between different OS versions. This can make verification on different machines (eg CI) problematic. A [custom comparer](https://github.com/VerifyTests/Verify/blob/master/docs/comparer.md) can be used to mitigate this.


## Compatibility with other Verify plugins

This projects is designed to be compatible with other Verify plugins. One common scenario for combining plugins is using [Verify.AngleSharp](https://github.com/VerifyTests/Verify.AngleSharp) to manipulate the verified html.

For example using the Verify.AngleSharp [Pretty Print](https://github.com/VerifyTests/Verify.AngleSharp?tab=readme-ov-file#pretty-print) extension.

<!-- snippet: UsageWithAngleSharp -->
<a id='snippet-UsageWithAngleSharp'></a>
```cs
var page = await browser.NewPageAsync();
await page.GotoAsync("http://localhost:5000");
await Verify(page)
    .PrettyPrintHtml();
```
<sup><a href='/src/Tests/PlaywrightTests.cs#L40-L47' title='Snippet source file'>snippet source</a> | <a href='#snippet-UsageWithAngleSharp' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

Without the `.PrettyPrintHtml()` the result is:

<!-- snippet: PlaywrightTests.PageUsage.verified.html -->
<a id='snippet-PlaywrightTests.PageUsage.verified.html'></a>
```html
<!DOCTYPE html><html lang="en"><head>
  <meta charset="utf-8">
  <title>The Title</title>
  <link href="https://getbootstrap.com/docs/4.0/dist/css/bootstrap.min.css" rel="stylesheet">
</head>
<body>
  <div class="jumbotron">
    <h1 class="display-4">The Awareness Of Relative Idealism</h1>
    <p class="lead">
      One hears it stated that a factor within the logical radical priority embodies the
      key principles behind the best practice marginalised certification project. The
      logical prevalent remediation makes this disconcertingly inevitable, but it is
      more likely that a metonymic reconstruction of the falsifiable religious baseline
      stimulates the discipline of resource planning and generally represses the linear
      constraints and the key business objectives.
    </p>
    <a id="someId" class="btn btn-primary btn-lg" href="#" role="button">Learn more</a>
  </div>

</body></html>
```
<sup><a href='/src/Tests/PlaywrightTests.PageUsage.verified.html#L1-L20' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightTests.PageUsage.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

but with it added, the result is:

<!-- snippet: PlaywrightTests.UsageWithAngleSharp.verified.html -->
<a id='snippet-PlaywrightTests.UsageWithAngleSharp.verified.html'></a>
```html
<!DOCTYPE html>
<html lang="en">
  <head>
    <meta charset="utf-8">
    <title>The Title</title>
    <link href="https://getbootstrap.com/docs/4.0/dist/css/bootstrap.min.css" rel="stylesheet">
  </head>
  <body>
    <div class="jumbotron">
      <h1 class="display-4">The Awareness Of Relative Idealism</h1>
      <p class="lead">
        One hears it stated that a factor within the logical radical priority embodies the       key principles behind the best practice marginalised certification project. The       logical prevalent remediation makes this disconcertingly inevitable, but it is       more likely that a metonymic reconstruction of the falsifiable religious baseline       stimulates the discipline of resource planning and generally represses the linear       constraints and the key business objectives.
      </p>
      <a id="someId" class="btn btn-primary btn-lg" href="#" role="button">Learn more</a>
    </div>
  </body>
</html>
```
<sup><a href='/src/Tests/PlaywrightTests.UsageWithAngleSharp.verified.html#L1-L17' title='Snippet source file'>snippet source</a> | <a href='#snippet-PlaywrightTests.UsageWithAngleSharp.verified.html' title='Start of snippet'>anchor</a></sup>
<!-- endSnippet -->

## Icon

[Crystal](https://thenounproject.com/term/crystal/1440050/) designed by [Monjin Friends](https://thenounproject.com/monjin.friends) from [The Noun Project](https://thenounproject.com).
