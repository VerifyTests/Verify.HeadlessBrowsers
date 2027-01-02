namespace VerifyTests;

public static partial class VerifyPlaywright
{
    /// <summary>
    /// Captures a series of screenshots, in place of one, with the time of the page moved on by
    /// <paramref name="interval" /> between each.
    /// </summary>
    /// <remarks>
    /// Time only moves between screenshots, so a frame is the same on every run. That requires the clock of the page
    /// to be paused, using <c>page.Clock.PauseAtAsync</c>, before navigating to the page.
    /// </remarks>
    /// <param name="settings">The settings of the verification.</param>
    /// <param name="count">The number of frames.</param>
    /// <param name="interval">The time between frames, in milliseconds.</param>
    /// <param name="action">
    /// Starts what is to be captured. The first frame is the page directly after it. Animations already running are
    /// completed before it runs, or returned to their start where they never complete. When null, the animations
    /// already on the page are captured from their start.
    /// </param>
    public static void CaptureFrames(this VerifySettings settings, int count, int interval, Func<Task>? action = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(count, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, 1);
        settings.Context["Playwright.CaptureFrames"] = new FrameCapturer(count, interval, action);
    }

    /// <inheritdoc cref="CaptureFrames(VerifySettings,int,int,Func{Task})" />
    public static SettingsTask CaptureFrames(this SettingsTask settings, int count, int interval, Func<Task>? action = null)
    {
        settings.CurrentSettings.CaptureFrames(count, interval, action);
        return settings;
    }

    internal static FrameCapturer? GetFrameCapturer(this IReadOnlyDictionary<string, object> context)
    {
        if (context.TryGetValue("Playwright.CaptureFrames", out var value))
        {
            return (FrameCapturer)value;
        }

        return null;
    }
}
