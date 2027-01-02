static class ElementConverter
{
    public static async Task<ConversionResult> ConvertPage(IPage page, IReadOnlyDictionary<string, object> context)
    {
        await context.WaitForLoadState(page);

        var options = context.GetPageScreenshotOptions();
        return await Convert(
            context,
            getPage: () => Task.FromResult(page),
            takeScreenshot: () => page.ScreenshotAsync(options),
            getHtml: async () =>
            {
                await page.RemovePlaywrightStyle();
                return await page.ContentAsync();
            },
            options.Type,
            options.Animations);
    }

    public static Task<ConversionResult> ConvertElement(IElementHandle element, IReadOnlyDictionary<string, object> context)
    {
        var options = context.GetElementScreenshotOptions();
        return Convert(
            context,
            getPage: async () =>
            {
                var frame = await element.OwnerFrameAsync();
                if (frame == null)
                {
                    throw new("The element is not in a page.");
                }

                return frame.Page;
            },
            takeScreenshot: () => element.ScreenshotAsync(options),
            getHtml: element.InnerHTMLAsync,
            options.Type,
            options.Animations);
    }

    public static Task<ConversionResult> ConvertLocator(ILocator locator, IReadOnlyDictionary<string, object> context)
    {
        var options = context.GetLocatorScreenshotOptions();
        return Convert(
            context,
            getPage: () => Task.FromResult(locator.Page),
            takeScreenshot: () => locator.ScreenshotAsync(options),
            getHtml: () => locator.InnerHTMLAsync(),
            options.Type,
            options.Animations);
    }

    static async Task<ConversionResult> Convert(
        IReadOnlyDictionary<string, object> context,
        Func<Task<IPage>> getPage,
        Func<Task<byte[]>> takeScreenshot,
        Func<Task<string>> getHtml,
        ScreenshotType? type,
        ScreenshotAnimations? animations)
    {
        var extension = type == ScreenshotType.Jpeg ? "jpg" : "png";
        var recorder = context.GetVideoRecorder();
        var capturer = context.GetFrameCapturer();
        var targets = new List<Target>();

        async Task AddHtml()
        {
            if (!context.GetScreenshotOnlyOption())
            {
                targets.Add(
                    new("html", await getHtml())
                    {
                        BypassComparersForSubsequentOnDifference = true
                    });
            }
        }

        if (capturer != null)
        {
            if (recorder != null)
            {
                throw new("RecordVideo and CaptureFrames cannot be used together. A video is recorded with time running, and frames are captured with it paused.");
            }

            if (animations == ScreenshotAnimations.Disabled)
            {
                throw new("CaptureFrames cannot be used with ScreenshotAnimations.Disabled, since that completes the animations before each frame.");
            }

            var page = await getPage();
            var frames = await capturer.Capture(page, context, takeScreenshot);
            await AddHtml();
            await FrameCapturer.Release(page);

            for (var index = 0; index < frames.Count; index++)
            {
                targets.Add(new(extension, new MemoryStream(frames[index]), $"frame_{index + 1:D4}"));
            }

            return new(null, targets);
        }

        Stream? video = null;
        if (recorder != null)
        {
            video = await recorder.Record(await getPage(), context);
        }

        var bytes = takeScreenshot();
        await AddHtml();
        var screenshot = new MemoryStream(await bytes);
        if (video == null)
        {
            targets.Add(new(extension, screenshot));
            return new(null, targets);
        }

        targets.Add(
            // Not converted, since a converter for images (Verify.ImageMagick has one) replaces this target with its
            // own, and the bypass is lost
            new(extension, screenshot, performConversion: false)
            {
                // A changed screenshot means the video is out of date
                BypassComparersForSubsequentOnDifference = true
            });
        targets.Add(new("webm", video));

        return new(null, targets);
    }
}
