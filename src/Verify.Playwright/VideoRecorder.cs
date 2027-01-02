class VideoRecorder(Func<Task> action, ScreencastStartOptions? options)
{
    public async Task<Stream> Record(IPage page, IReadOnlyDictionary<string, object> context)
    {
        if (options?.Path != null)
        {
            throw new("ScreencastStartOptions Path not supported.");
        }

        // Playwright only writes a video to a path, and the extension is what selects the format
        using var file = new TempFile(".webm");
        await page.Screencast.StartAsync(
            new ScreencastStartOptions(options ?? new())
            {
                Path = file.Path
            });
        try
        {
            await action();
            // The action can have navigated
            await context.WaitForLoadState(page);
        }
        finally
        {
            await page.Screencast.StopAsync();
        }

        return new MemoryStream(await File.ReadAllBytesAsync(file.Path));
    }
}
