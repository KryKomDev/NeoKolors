// NeoKolors
// Copyright (c) 2026 KryKom

using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Inline;

namespace NeoKolors.Tui.Widgets;

/// <summary>
///     Convenient entry points and helper methods for rendering inline terminal widgets and
///     live elements.
/// </summary>
public static class NKWidgets {

    /// <summary>
    ///     Executes an asynchronous operation while rendering an animated inline spinner and
    ///     status message.
    /// </summary>
    /// <param name="initialText">The initial message displayed beside the spinner.</param>
    /// <param name="action">The asynchronous workload to execute.</param>
    /// <param name="configure">
    ///     An optional action to configure the underlying
    ///     <see cref="StatusElement" />.
    /// </param>
    /// <param name="spinnerStyle">Optional custom spinner frame preset.</param>
    /// <param name="persistOnExit">
    ///     Whether to preserve the final status line on console upon
    ///     completion.
    /// </param>
    /// <param name="cancellationToken">An optional cancellation token.</param>
    /// <param name="configureHost">
    ///     An optional action to configure the
    ///     <see cref="InlineLifecycleHost" />.
    /// </param>
    public static async Task StatusAsync(
        string                       initialText,
        Func<StatusContext, Task>    action,
        Action<StatusElement>?       configure         = null,
        SpinnerStyle?                spinnerStyle      = null,
        bool                         persistOnExit     = true,
        CancellationToken            cancellationToken = default,
        Action<InlineLifecycleHost>? configureHost     = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        var statusElement = new StatusElement(initialText, spinnerStyle);
        configure?.Invoke(statusElement);

        await StatusAsync(statusElement, action, null, persistOnExit, cancellationToken, configureHost).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes an asynchronous operation while rendering an animated inline spinner and
    ///     status message.
    /// </summary>
    public static Task StatusAsync(
        string                    initialText,
        Func<StatusContext, Task> action,
        SpinnerStyle?             spinnerStyle,
        bool                      persistOnExit     = true,
        CancellationToken         cancellationToken = default
    ) =>
        StatusAsync(initialText, action, null, spinnerStyle, persistOnExit, cancellationToken);

    /// <summary>
    ///     Executes an asynchronous operation while rendering an animated inline spinner and
    ///     status message using a preconfigured <see cref="StatusElement" />.
    /// </summary>
    /// <param name="statusElement">The preconfigured status element to display.</param>
    /// <param name="action">The asynchronous workload to execute.</param>
    /// <param name="configure">
    ///     An optional additional action to configure the
    ///     <see cref="StatusElement" />.
    /// </param>
    /// <param name="persistOnExit">
    ///     Whether to preserve the final status line on console upon
    ///     completion.
    /// </param>
    /// <param name="cancellationToken">An optional cancellation token.</param>
    /// <param name="configureHost">
    ///     An optional action to configure the
    ///     <see cref="InlineLifecycleHost" />.
    /// </param>
    public static async Task StatusAsync(
        StatusElement                statusElement,
        Func<StatusContext, Task>    action,
        Action<StatusElement>?       configure         = null,
        bool                         persistOnExit     = true,
        CancellationToken            cancellationToken = default,
        Action<InlineLifecycleHost>? configureHost     = null
    ) {
        ArgumentNullException.ThrowIfNull(statusElement);
        ArgumentNullException.ThrowIfNull(action);

        configure?.Invoke(statusElement);

        var host = new InlineLifecycleHost {
            PersistOnExit = persistOnExit
        };

        configureHost?.Invoke(host);

        await host.RunAsync(
            statusElement,
            async inlineCtx => {
                var statusCtx = new StatusContext(statusElement, inlineCtx);

                try {
                    await action(statusCtx).ConfigureAwait(false);

                    if (!statusElement.IsCompleted.AsT && !statusElement.IsFailed.AsT)
                        statusCtx.Success();
                }
                catch (Exception) {
                    statusCtx.Fail();

                    throw;
                }
            },
            cancellationToken
        ).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an animated inline spinner and status
    ///     message.
    /// </summary>
    public static void Status(
        string                       initialText,
        Action<StatusContext>        action,
        Action<StatusElement>?       configure     = null,
        SpinnerStyle?                spinnerStyle  = null,
        bool                         persistOnExit = true,
        Action<InlineLifecycleHost>? configureHost = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        StatusAsync(
            initialText,
            ctx => {
                action(ctx);

                return Task.CompletedTask;
            },
            configure,
            spinnerStyle,
            persistOnExit,
            default,
            configureHost
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an animated inline spinner and status
    ///     message.
    /// </summary>
    public static void Status(
        string                initialText,
        Action<StatusContext> action,
        SpinnerStyle?         spinnerStyle,
        bool                  persistOnExit = true
    ) {
        Status(initialText, action, null, spinnerStyle, persistOnExit);
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an animated inline spinner and status
    ///     message using a preconfigured <see cref="StatusElement" />.
    /// </summary>
    public static void Status(
        StatusElement                statusElement,
        Action<StatusContext>        action,
        Action<StatusElement>?       configure     = null,
        bool                         persistOnExit = true,
        Action<InlineLifecycleHost>? configureHost = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        StatusAsync(
            statusElement,
            ctx => {
                action(ctx);

                return Task.CompletedTask;
            },
            configure,
            persistOnExit,
            default,
            configureHost
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Executes an asynchronous operation while rendering an inline progress bar and
    ///     descriptive title.
    /// </summary>
    /// <param name="title">The title text displayed above or beside the progress bar.</param>
    /// <param name="action">The asynchronous workload to execute.</param>
    /// <param name="configure">
    ///     An optional action to configure the underlying
    ///     <see cref="ProgressBarElement" />.
    /// </param>
    /// <param name="persistOnExit">
    ///     Whether to preserve the progress bar on console upon
    ///     completion.
    /// </param>
    /// <param name="cancellationToken">An optional cancellation token.</param>
    /// <param name="configureHost">
    ///     An optional action to configure the
    ///     <see cref="InlineLifecycleHost" />.
    /// </param>
    public static async Task ProgressAsync(
        string                       title,
        Func<ProgressContext, Task>  action,
        Action<ProgressBarElement>?  configure         = null,
        bool                         persistOnExit     = true,
        CancellationToken            cancellationToken = default,
        Action<InlineLifecycleHost>? configureHost     = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        var bar = new ProgressBarElement();
        configure?.Invoke(bar);

        await ProgressAsync(bar, title, action, null, persistOnExit, cancellationToken, configureHost).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes an asynchronous operation while rendering an inline progress bar and
    ///     descriptive title, allowing configuration of both the progress bar and title text
    ///     element.
    /// </summary>
    /// <param name="title">The title text displayed above or beside the progress bar.</param>
    /// <param name="action">The asynchronous workload to execute.</param>
    /// <param name="configure">
    ///     An optional action to configure both the progress bar and the title
    ///     element.
    /// </param>
    /// <param name="persistOnExit">
    ///     Whether to preserve the progress bar on console upon
    ///     completion.
    /// </param>
    /// <param name="cancellationToken">An optional cancellation token.</param>
    /// <param name="configureHost">
    ///     An optional action to configure the
    ///     <see cref="InlineLifecycleHost" />.
    /// </param>
    public static async Task ProgressAsync(
        string                           title,
        Func<ProgressContext, Task>      action,
        Action<ProgressBarElement, Text> configure,
        bool                             persistOnExit     = true,
        CancellationToken                cancellationToken = default,
        Action<InlineLifecycleHost>?     configureHost     = null
    ) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(configure);

        var bar        = new ProgressBarElement();
        var descSignal = new Signal<string>(title);
        var titleText  = new Text((Func<AnsiString>)(() => new AnsiString(descSignal.Value)));

        configure.Invoke(bar, titleText);

        var layout = Flex.Column(
            titleText,
            bar
        );

        var host = new InlineLifecycleHost {
            PersistOnExit = persistOnExit
        };

        configureHost?.Invoke(host);

        await host.RunAsync(
            layout,
            async inlineCtx => {
                var progCtx = new ProgressContext(bar, descSignal, inlineCtx, titleText);
                await action(progCtx).ConfigureAwait(false);
            },
            cancellationToken
        ).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes an asynchronous operation while rendering an inline progress bar and
    ///     descriptive title using a preconfigured <see cref="ProgressBarElement" />.
    /// </summary>
    public static async Task ProgressAsync(
        ProgressBarElement           progressBar,
        string                       title,
        Func<ProgressContext, Task>  action,
        Action<ProgressBarElement>?  configure         = null,
        bool                         persistOnExit     = true,
        CancellationToken            cancellationToken = default,
        Action<InlineLifecycleHost>? configureHost     = null
    ) {
        ArgumentNullException.ThrowIfNull(progressBar);
        ArgumentNullException.ThrowIfNull(action);

        configure?.Invoke(progressBar);

        var descSignal = new Signal<string>(title);
        var titleText  = new Text((Func<AnsiString>)(() => new AnsiString(descSignal.Value)));

        IElement layout = string.IsNullOrEmpty(title)
            ? progressBar
            : Flex.Column(titleText, progressBar);

        var host = new InlineLifecycleHost {
            PersistOnExit = persistOnExit
        };

        configureHost?.Invoke(host);

        await host.RunAsync(
            layout,
            async inlineCtx => {
                var progCtx = new ProgressContext(progressBar, descSignal, inlineCtx, titleText);
                await action(progCtx).ConfigureAwait(false);
            },
            cancellationToken
        ).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes an asynchronous operation while rendering an inline progress bar using a
    ///     preconfigured <see cref="ProgressBarElement" /> without a title header.
    /// </summary>
    public static Task ProgressAsync(
        ProgressBarElement           progressBar,
        Func<ProgressContext, Task>  action,
        Action<ProgressBarElement>?  configure         = null,
        bool                         persistOnExit     = true,
        CancellationToken            cancellationToken = default,
        Action<InlineLifecycleHost>? configureHost     = null
    ) =>
        ProgressAsync(
            progressBar,
            string.Empty,
            action,
            configure,
            persistOnExit,
            cancellationToken,
            configureHost
        );

    /// <summary>
    ///     Executes an asynchronous operation while rendering an inline progress bar and
    ///     descriptive title.
    /// </summary>
    public static Task ProgressAsync(
        string                      title,
        Func<ProgressContext, Task> action,
        bool                        persistOnExit,
        CancellationToken           cancellationToken = default
    ) =>
        ProgressAsync(
            title,
            action,
            (Action<ProgressBarElement>?)null,
            persistOnExit,
            cancellationToken
        );

    /// <summary>
    ///     Executes a synchronous operation while rendering an inline progress bar and descriptive
    ///     title.
    /// </summary>
    public static void Progress(
        string                       title,
        Action<ProgressContext>      action,
        Action<ProgressBarElement>?  configure     = null,
        bool                         persistOnExit = true,
        Action<InlineLifecycleHost>? configureHost = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        ProgressAsync(
            title,
            ctx => {
                action(ctx);

                return Task.CompletedTask;
            },
            configure,
            persistOnExit,
            default,
            configureHost
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an inline progress bar and descriptive
    ///     title, allowing configuration of both the progress bar and title text element.
    /// </summary>
    public static void Progress(
        string                           title,
        Action<ProgressContext>          action,
        Action<ProgressBarElement, Text> configure,
        bool                             persistOnExit = true,
        Action<InlineLifecycleHost>?     configureHost = null
    ) {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(configure);

        ProgressAsync(
            title,
            ctx => {
                action(ctx);

                return Task.CompletedTask;
            },
            configure,
            persistOnExit,
            default,
            configureHost
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an inline progress bar and descriptive
    ///     title.
    /// </summary>
    public static void Progress(
        string                  title,
        Action<ProgressContext> action,
        bool                    persistOnExit
    ) {
        Progress(title, action, (Action<ProgressBarElement>?)null, persistOnExit);
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an inline progress bar and descriptive
    ///     title using a preconfigured <see cref="ProgressBarElement" />.
    /// </summary>
    public static void Progress(
        ProgressBarElement           progressBar,
        string                       title,
        Action<ProgressContext>      action,
        Action<ProgressBarElement>?  configure     = null,
        bool                         persistOnExit = true,
        Action<InlineLifecycleHost>? configureHost = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        ProgressAsync(
            progressBar,
            title,
            ctx => {
                action(ctx);

                return Task.CompletedTask;
            },
            configure,
            persistOnExit,
            default,
            configureHost
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Executes a synchronous operation while rendering an inline progress bar using a
    ///     preconfigured <see cref="ProgressBarElement" />.
    /// </summary>
    public static void Progress(
        ProgressBarElement           progressBar,
        Action<ProgressContext>      action,
        Action<ProgressBarElement>?  configure     = null,
        bool                         persistOnExit = true,
        Action<InlineLifecycleHost>? configureHost = null
    ) {
        Progress(progressBar, string.Empty, action, configure, persistOnExit, configureHost);
    }

    /// <summary>
    ///     Executes an asynchronous operation while continuously rendering an arbitrary
    ///     declarative UI element hierarchy inline.
    /// </summary>
    /// <param name="root">
    ///     The root visual element (e.g. composed of Flex, Grid, Border, Table,
    ///     Text, or custom widgets).
    /// </param>
    /// <param name="action">The workload to execute while the UI is live.</param>
    /// <param name="fps">Target frame rate for redrawing.</param>
    /// <param name="persistOnExit">
    ///     Whether the rendered UI remains visible on the console after
    ///     exit.
    /// </param>
    /// <param name="cancellationToken">An optional cancellation token.</param>
    /// <param name="configureHost">
    ///     An optional action to configure the
    ///     <see cref="InlineLifecycleHost" />.
    /// </param>
    public static async Task LiveAsync(
        IElement                     root,
        Func<InlineContext, Task>    action,
        int                          fps               = 20,
        bool                         persistOnExit     = true,
        CancellationToken            cancellationToken = default,
        Action<InlineLifecycleHost>? configureHost     = null
    ) {
        ArgumentNullException.ThrowIfNull(root);
        ArgumentNullException.ThrowIfNull(action);

        var host = new InlineLifecycleHost {
            TargetFps     = fps,
            PersistOnExit = persistOnExit
        };

        configureHost?.Invoke(host);

        await host.RunAsync(root, action, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    ///     Executes a synchronous operation while continuously rendering an arbitrary declarative
    ///     UI element hierarchy inline.
    /// </summary>
    public static void Live(
        IElement                     root,
        Action<InlineContext>        action,
        int                          fps           = 20,
        bool                         persistOnExit = true,
        Action<InlineLifecycleHost>? configureHost = null
    ) {
        ArgumentNullException.ThrowIfNull(action);

        LiveAsync(
            root,
            ctx => {
                action(ctx);

                return Task.CompletedTask;
            },
            fps,
            persistOnExit,
            default,
            configureHost
        ).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Renders an arbitrary declarative UI element hierarchy once directly to the console
    ///     inline stream.
    /// </summary>
    /// <param name="root">The root visual element to render.</param>
    /// <param name="width">An optional explicit terminal column width to format against.</param>
    public static void Render(IElement root, int? width = null) {
        ArgumentNullException.ThrowIfNull(root);

        var terminalWidth = Math.Max(10, width ?? NKConsole.WindowSize.X);
        var layoutCtx     = new LayoutContext(new Size2D(terminalWidth, 1000), new Size2D(terminalWidth, 1000));
        var measured      = root.Measure(layoutCtx);
        var targetHeight  = Math.Max(1, measured.Y);

        var screen = new NKInlineScreen(terminalWidth, targetHeight);
        screen.Clean();
        var renderCtx = new RenderContext(screen);
        root.Render(renderCtx, screen.Size);

        NKConsole.OutputDriver.Write(EscapeCodes.GetDecRst(EscapeCodes.DecMode.AUTOWRAP));

        try {
            screen.Render();
            screen.Finish();
        }
        finally {
            NKConsole.OutputDriver.Write(EscapeCodes.GetDecSet(EscapeCodes.DecMode.AUTOWRAP));
        }
    }
}