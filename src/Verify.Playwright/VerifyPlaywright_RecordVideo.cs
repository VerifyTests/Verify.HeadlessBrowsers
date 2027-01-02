namespace VerifyTests;

public static partial class VerifyPlaywright
{
    /// <summary>
    /// Records a video of the page while <paramref name="action" /> runs, and adds it to the snapshot as a webm.
    /// </summary>
    /// <remarks>
    /// The html and the screenshot are captured once <paramref name="action" /> has completed, and decide if the
    /// verification passes. The bytes of a video differ on every run, so a video that differs is not a failure. It is
    /// replaced when the html or the screenshot differ.
    /// </remarks>
    [OverloadResolutionPriority(1)]
    public static void RecordVideo(this VerifySettings settings, Func<Task> action, ScreencastStartOptions? options = null)
    {
        settings.Context["Playwright.RecordVideo"] = new VideoRecorder(action, options);
        // Scoped to this verification, so any other webm is still compared
        settings.UseStreamComparer((_, _, _) => Task.FromResult(CompareResult.Equal), "webm");
    }

    /// <inheritdoc cref="RecordVideo(VerifySettings,Func{Task},ScreencastStartOptions)" />
    [OverloadResolutionPriority(1)]
    public static SettingsTask RecordVideo(this SettingsTask settings, Func<Task> action, ScreencastStartOptions? options = null)
    {
        settings.CurrentSettings.RecordVideo(action, options);
        return settings;
    }

    internal static VideoRecorder? GetVideoRecorder(this IReadOnlyDictionary<string, object> context)
    {
        if (context.TryGetValue("Playwright.RecordVideo", out var value))
        {
            return (VideoRecorder)value;
        }

        return null;
    }
}
