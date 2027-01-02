class FrameCapturer(int count, int interval, Func<Task>? action)
{
    // The clock of the page drives its script, but not its animations: those run on the timeline of the document. So
    // each animation is paused when first seen, and from then on is only moved by this script.
    //
    // State is kept on the window, rather than in a handle, so that a navigation or a new iframe starts afresh.
    const string script =
        """
        ([operation, milliseconds]) => {
            const key = Symbol.for('Verify.CaptureFrames');

            const create = () => {
                const held = new Set();
                // Those held, and not yet returned to their start
                const starting = new Set();

                // getAnimations does not include what is inside a shadow root
                const roots = root => [
                    root,
                    ...[...root.querySelectorAll('*')]
                        .filter(_ => _.shadowRoot)
                        .flatMap(_ => roots(_.shadowRoot))
                ];
                // An animation on a scroll timeline is moved by scrolling, not by time
                const animations = () => roots(document)
                    .flatMap(_ => _.getAnimations())
                    .filter(_ => _.timeline instanceof DocumentTimeline);
                const endOf = animation => animation.effect.getComputedTiming().endTime;

                const moveToStart = (animation, offset) =>
                    animation.currentTime = animation.playbackRate < 0 ? endOf(animation) - offset : offset;

                const hold = () => {
                    for (const animation of animations()) {
                        const isNew = animation.playState === 'finished' && !held.has(animation);
                        if (animation.playState !== 'running' && !isNew) {
                            continue;
                        }

                        held.add(animation);
                        starting.add(animation);
                        animation.pause();
                        moveToStart(animation, 0.01);
                    }
                };

                // The browser draws some animations (transform, opacity) without the page, and so can have drawn one
                // further on than the page knows. Going straight to the start is then no change to the page, and what
                // was drawn is left on screen. So hold stops just off the start, and once that has been rendered, going
                // to the start is a change.
                const rewind = () => {
                    for (const animation of starting) {
                        if (animation.playState === 'paused') {
                            moveToStart(animation, 0);
                        }
                    }

                    starting.clear();
                };

                const settle = () => {
                    for (const animation of animations()) {
                        if (animation.playState === 'running' && endOf(animation) !== Infinity) {
                            animation.finish();
                        }

                        if (animation.playState === 'finished') {
                            held.add(animation);
                        }
                    }

                    hold();
                };

                const advance = milliseconds => {
                    hold();
                    rewind();
                    for (const animation of held) {
                        // Finished, or canceled by the page
                        if (animation.playState !== 'paused') {
                            continue;
                        }

                        const time = animation.currentTime + milliseconds * animation.playbackRate;
                        if (time <= 0 || time >= endOf(animation)) {
                            // Rather than setting the time, so that the page is told it has finished
                            animation.finish();
                        } else {
                            animation.currentTime = time;
                        }
                    }
                };

                const release = () => {
                    window.removeEventListener('transitionrun', hold, true);
                    window.removeEventListener('animationstart', hold, true);
                    delete window[key];
                    for (const animation of held) {
                        if (animation.playState === 'paused') {
                            animation.play();
                        }
                    }
                };

                // Hold an animation as it starts. One shorter than a round trip to the browser would otherwise be
                // over before it was seen.
                window.addEventListener('transitionrun', hold, true);
                window.addEventListener('animationstart', hold, true);

                return {hold, rewind, settle, advance, release};
            };

            window[key] ??= create();
            window[key][operation](milliseconds);
        }
        """;

    public async Task<IReadOnlyList<byte[]>> Capture(IPage page, IReadOnlyDictionary<string, object> context, Func<Task<byte[]>> takeScreenshot)
    {
        await ThrowIfTimeIsRunning(page);

        if (action != null)
        {
            await Run(page, "settle");
            await Run(page, "rewind");
            await action();
            // The action can have navigated
            await context.WaitForLoadState(page);
        }

        await Run(page, "hold");
        await Run(page, "rewind");
        var frames = new List<byte[]>(count)
        {
            await takeScreenshot()
        };
        while (frames.Count < count)
        {
            // Animations before script, so that one started by script in this interval is at its start in this frame
            // no matter how soon it was held
            await Run(page, "advance", interval);
            await page.Clock.RunForAsync(interval);
            await Run(page, "hold");
            await Run(page, "rewind");
            frames.Add(await takeScreenshot());
        }

        return frames;
    }

    /// <summary>
    /// Lets the animations run again. Once everything has been captured, since that lets the page change.
    /// </summary>
    public static Task Release(IPage page) =>
        Run(page, "release");

    static async Task Run(IPage page, string operation, int milliseconds = 0)
    {
        foreach (var frame in page.Frames)
        {
            await frame.EvaluateAsync(script, new object[] {operation, milliseconds});
        }

        await WaitForRender(page);
    }

    // The page is told that an animation has finished (transitionend, onfinish) when it next renders, and can respond with
    // further changes. Without waiting for that, it would race the screenshot. The finish of an animation that has no
    // target is what is waited on, since requestAnimationFrame is driven by the paused clock.
    static Task WaitForRender(IPage page) =>
        page.EvaluateAsync(
            """
            () => new Promise(resolve => {
                const marker = new Animation(new KeyframeEffect(null, null, 1));
                marker.onfinish = resolve;
                marker.finish();
            }).then(() => null)
            """);

    // With the time of the page running, how far script gets before each screenshot depends on the speed of the
    // machine. That would be a snapshot that fails at random.
    static async Task ThrowIfTimeIsRunning(IPage page)
    {
        var start = await GetTime(page);
        await Task.Delay(50);
        if (start != await GetTime(page))
        {
            throw new("CaptureFrames requires the clock of the page to be paused. Before navigating to the page, call `await page.Clock.PauseAtAsync(\"2000-01-01\")`.");
        }
    }

    static Task<double> GetTime(IPage page) =>
        page.EvaluateAsync<double>("() => performance.now()");
}
