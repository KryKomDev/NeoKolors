// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Inline;

namespace NeoKolors.Tui.Widgets;

/// <summary>
///     Execution context for updating an active inline progress bar.
/// </summary>
public class ProgressContext {
    private readonly ProgressBarElement _progressBar;
    private readonly Signal<string>     _descriptionSignal;
    private readonly InlineContext      _inlineContext;
    private readonly Text?              _titleElement;

    /// <summary>
    ///     Gets the underlying progress bar element being rendered.
    /// </summary>
    public ProgressBarElement ProgressBar => _progressBar;

    /// <summary>
    ///     Gets the underlying progress bar element being rendered (alias for
    ///     <see cref="ProgressBar" />).
    /// </summary>
    public ProgressBarElement Element => _progressBar;

    /// <summary>
    ///     Gets the optional <see cref="Text" /> element displaying the title/description.
    /// </summary>
    public Text? TitleElement => _titleElement;

    /// <summary>
    ///     Gets the reactive signal holding the description title text.
    /// </summary>
    public Signal<string> DescriptionSignal => _descriptionSignal;

    /// <summary>
    ///     Gets the underlying inline execution context.
    /// </summary>
    public InlineContext InlineContext => _inlineContext;

    /// <summary>
    ///     Gets or sets whether the widget remains rendered on the console after execution
    ///     finishes.
    /// </summary>
    public bool PersistOnExit {
        get => _inlineContext.PersistOnExit;
        set => _inlineContext.PersistOnExit = value;
    }

    /// <summary>
    ///     Gets or sets the current progress value between 0.0 and 1.0.
    /// </summary>
    public double Value {
        get => _progressBar.Value.AsT;
        set {
            _progressBar.Value = value;
            _inlineContext.Invalidate();
        }
    }

    /// <summary>
    ///     Gets or sets the descriptive title/status displayed with the progress bar.
    /// </summary>
    public string Description {
        get => _descriptionSignal.Value;
        set {
            _descriptionSignal.Value = value;
            _inlineContext.Invalidate();
        }
    }

    /// <summary>
    ///     Gets the total elapsed time since the progress bar started.
    /// </summary>
    public TimeSpan ElapsedTime => _inlineContext.ElapsedTime;

    /// <summary>
    ///     Gets the cancellation token for the active operation.
    /// </summary>
    public CancellationToken CancellationToken => _inlineContext.CancellationToken;

    public ProgressContext(
        ProgressBarElement progressBar,
        Signal<string>     descriptionSignal,
        InlineContext      inlineContext,
        Text?              titleElement = null
    ) {
        _progressBar       = progressBar;
        _descriptionSignal = descriptionSignal;
        _inlineContext     = inlineContext;
        _titleElement      = titleElement;
    }

    /// <summary>
    ///     Requests an immediate screen redraw.
    /// </summary>
    public void Invalidate() => _inlineContext.Invalidate();

    /// <summary>
    ///     Reports a progress update and immediately requests a screen redraw.
    /// </summary>
    /// <param name="progress">The progress value between 0.0 and 1.0.</param>
    public void Report(double progress) {
        Value = progress;
    }

    /// <summary>
    ///     Reports both a progress update and a description update simultaneously.
    /// </summary>
    /// <param name="progress">The progress value between 0.0 and 1.0.</param>
    /// <param name="description">The updated description message.</param>
    public void Report(double progress, string description) {
        _progressBar.Value       = progress;
        _descriptionSignal.Value = description;
        _inlineContext.Invalidate();
    }
}