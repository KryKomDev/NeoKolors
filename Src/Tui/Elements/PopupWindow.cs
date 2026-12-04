// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     A styled window container element with title bar, optional close button, borders,
///     background fill, drop shadow, and a single child element as its sole interior content.
/// </summary>
public class PopupWindow : IElementContainer {
    /// <summary>The sole child element hosted inside the window.</summary>
    public required Bindable<IElement> Child { get; init; }

    /// <inheritdoc />
    public IEnumerable<IElement> GetChildren() {
        var child = Child.AsT;

        if (child != null)
            yield return child;
    }

    /// <summary>Backwards-compatible alias for <see cref="Child" />.</summary>
    public Bindable<IElement> Content => Child;

    /// <summary>Title displayed along the top border frame.</summary>
    public Bindable<AnsiString?> Title { get; init; } = default;

    /// <summary>Horizontal alignment of the title within the top border.</summary>
    public Bindable<HorizontalAlign> TitleAlignment { get; init; } = HorizontalAlign.LEFT;

    /// <summary>Visual styling applied to the window title text.</summary>
    public Bindable<NKStyle?> TitleStyle { get; init; } = default;

    /// <summary>Border frame style used to draw the window outline.</summary>
    public Bindable<IBorderStyle> BorderStyle { get; init; } = NKBorderStyle.GetNormal();

    /// <summary>Opaque background fill color for the window interior.</summary>
    public Bindable<NKColor?> Background { get; init; } = NKColor.DarkGray;

    /// <summary>Inner padding between the window border and its child content.</summary>
    public Bindable<Spacing> Padding { get; init; } = new Spacing(0, 1);

    /// <summary>Outer margin surrounding the window.</summary>
    public Bindable<Spacing> Margin { get; init; } = default;

    /// <summary>Sizing constraints applied to the window.</summary>
    public Bindable<Sizing> Sizing { get; init; } = default;

    /// <summary>Whether to show an interactive close button in the top right corner.</summary>
    public Bindable<bool> ShowCloseButton { get; init; } = true;

    /// <summary>Visual glyph text for the close button. Default is "[✕]".</summary>
    public Bindable<string> CloseButtonText { get; init; } = "[✕]";

    /// <summary>Styling for the close button text.</summary>
    public Bindable<NKStyle> CloseButtonStyle { get; init; } = new NKStyle();

    /// <summary>Whether to render a 1-character drop shadow behind the window.</summary>
    public Bindable<bool> ShowShadow { get; init; } = false;

    /// <summary>Character cell used to draw the window drop shadow.</summary>
    public Bindable<char> ShadowChar { get; init; } = ' ';

    /// <summary>Styling applied to the drop shadow cells.</summary>
    public Bindable<NKStyle> ShadowStyle { get; init; } = new NKStyle(NKColor.Black, NKColor.Black);

    /// <summary>Optional callback invoked when the window close button is clicked.</summary>
    public Action? OnClose { get; init; }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public PopupWindow(
        IElement      child,
        AnsiString?   title           = null,
        Action?       onClose         = null,
        bool          showCloseButton = true,
        bool          showShadow      = false,
        NKColor?      background      = null,
        IBorderStyle? borderStyle     = null,
        Spacing       padding         = default,
        Sizing        sizing          = default
    ) {
        Child           = child ?? throw new ArgumentNullException(nameof(child));
        Title           = title;
        OnClose         = onClose;
        ShowCloseButton = showCloseButton;
        ShowShadow      = showShadow;
        Sizing          = sizing;

        if (background.HasValue)
            Background = background.Value;

        if (borderStyle is not null)
            BorderStyle = borderStyle;

        if (padding != default)
            Padding = padding;
    }

    [System.Diagnostics.CodeAnalysis.SetsRequiredMembers]
    public PopupWindow(
        Bindable<IElement>         child,
        Bindable<AnsiString?>      title            = default,
        Bindable<HorizontalAlign>? titleAlignment   = null,
        Bindable<NKStyle?>?        titleStyle       = null,
        Bindable<IBorderStyle>?    borderStyle      = null,
        Bindable<NKColor?>?        background       = null,
        Bindable<Spacing>?         padding          = null,
        Bindable<Spacing>?         margin           = null,
        Bindable<Sizing>?          sizing           = null,
        Bindable<bool>?            showCloseButton  = null,
        Bindable<string>?          closeButtonText  = null,
        Bindable<NKStyle>?         closeButtonStyle = null,
        Bindable<bool>?            showShadow       = null,
        Bindable<char>?            shadowChar       = null,
        Bindable<NKStyle>?         shadowStyle      = null,
        Action?                    onClose          = null
    ) {
        Child = child;

        if (title.Value is not null)
            Title = title;

        if (titleAlignment.HasValue)
            TitleAlignment = titleAlignment.Value;

        if (titleStyle.HasValue)
            TitleStyle = titleStyle.Value;

        if (borderStyle.HasValue)
            BorderStyle = borderStyle.Value;

        if (background.HasValue)
            Background = background.Value;

        if (padding.HasValue)
            Padding = padding.Value;

        if (margin.HasValue)
            Margin = margin.Value;

        if (sizing.HasValue)
            Sizing = sizing.Value;

        if (showCloseButton.HasValue)
            ShowCloseButton = showCloseButton.Value;

        if (closeButtonText.HasValue)
            CloseButtonText = closeButtonText.Value;

        if (closeButtonStyle.HasValue)
            CloseButtonStyle = closeButtonStyle.Value;

        if (showShadow.HasValue)
            ShowShadow = showShadow.Value;

        if (shadowChar.HasValue)
            ShadowChar = shadowChar.Value;

        if (shadowStyle.HasValue)
            ShadowStyle = shadowStyle.Value;

        if (onClose is not null)
            OnClose = onClose;
    }

    public Size2D Measure(LayoutContext context) {
        var borderStyle = BorderStyle.AsT ?? NKBorderStyle.GetNormal();
        var borderBox   = borderStyle.GetBorderBox(Size2D.Zero);
        var margin      = Margin.AsT.Resolve(context);
        var padding     = Padding.AsT.Resolve(context);

        var overheadX = borderBox.X + margin.Horizontal + padding.Horizontal;
        var overheadY = borderBox.Y + margin.Vertical   + padding.Vertical;

        // Content measure
        var childAvailableW = Math.Max(0, context.Parent.X - overheadX);
        var childAvailableH = Math.Max(0, context.Parent.Y - overheadY);

        var child = Child.AsT;

        var childDesired = child?.Measure(new LayoutContext(new Size2D(childAvailableW, childAvailableH), context.Screen))
            ?? Size2D.Zero;

        // Title and close button overhead
        var title      = Title.AsT;
        var titleLen   = title?.Length ?? 0;
        var showClose  = ShowCloseButton.AsT;
        var closeLen   = showClose ? CloseButtonText.AsT.Length + 1 : 0;
        var headerMinW = titleLen > 0 ? titleLen                + closeLen + 6 : closeLen + 4;

        var naturalW = Math.Max(childDesired.X, headerMinW) + overheadX;
        var naturalH = childDesired.Y                       + overheadY;

        if (ShowShadow.AsT) {
            naturalW += 1;
            naturalH += 1;
        }

        var naturalSize = new Size2D(naturalW, naturalH);
        var sizing      = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, naturalSize, false) : naturalSize;
    }

    public void Render(RenderContext context, Size2D parent) {
        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        RenderCore(context, layoutContext, actualParent);
    }

    internal void RenderMeasured(RenderContext context, Size2D measuredSize) {
        var layoutContext = new LayoutContext(measuredSize, context.Size);
        RenderCore(context, layoutContext, measuredSize);
    }

    private void RenderCore(RenderContext context, LayoutContext layoutContext, Size2D actualParent) {
        var margin = Margin.AsT.Resolve(layoutContext);
        var origin = new Point2D(margin.Left, margin.Top);

        var totalW = Math.Max(0, actualParent.X - margin.Horizontal);
        var totalH = Math.Max(0, actualParent.Y - margin.Vertical);

        if (totalW <= 0 || totalH <= 0)
            return;

        var showShadow = ShowShadow.AsT;
        var windowW    = showShadow ? Math.Max(4, totalW - 1) : totalW;
        var windowH    = showShadow ? Math.Max(3, totalH - 1) : totalH;

        // 1. Draw drop shadow if enabled
        if (showShadow && windowW > 2 && windowH > 2) {
            var sChar  = ShadowChar.AsT;
            var sStyle = ShadowStyle.AsT;
            var sAnsi  = new AnsiChar(sChar, sStyle);

            // Right shadow column
            context.DrawVerticalLine(sAnsi, origin.X + windowW, origin.Y + 1, windowH, 0);

            // Bottom shadow row
            context.DrawHorizontalLine(sAnsi, origin.X + 2, origin.Y + windowH, windowW - 1, 0);
        }

        // 2. Window interior background fill
        var bg = Background.AsT;

        if (bg.HasValue)
            context.DrawRect(
                new AnsiChar(' ', new NKStyle(NKColor.Inherit, bg.Value)),
                origin.X,
                origin.Y,
                windowW,
                windowH,
                0
            );

        // 3. Draw border outline
        var borderStyle = BorderStyle.AsT ?? NKBorderStyle.GetNormal();

        borderStyle.Draw(
            new Rect2D(context.Origin + origin, new Size2D(windowW, windowH)),
            context.Canvas,
            context.ZIndex
        );

        // 4. Render Title in top border frame
        var title     = Title.AsT;
        var showClose = ShowCloseButton.AsT;
        var closeText = CloseButtonText.AsT;
        var closeW    = showClose ? closeText.Length : 0;

        if (title is not null && title.Length > 0 && windowW > 6) {
            var styledTitle = TitleStyle.AsT is { } titleStyle
                ? new AnsiString(title, titleStyle)
                : title;

            var titleDisplay = " " + styledTitle + " ";

            var titleLen = titleDisplay.Length;

            var availTitleSpace = Math.Max(0, windowW - 4 - (showClose ? closeW + 2 : 0));

            if (titleLen > availTitleSpace && availTitleSpace > 3) {
                titleDisplay = titleDisplay.Substring(0, availTitleSpace);
                titleLen     = titleDisplay.Length;
            }

            var titleX = TitleAlignment.AsT switch {
                HorizontalAlign.CENTER => Math.Max(2, (windowW - titleLen) / 2),
                HorizontalAlign.RIGHT  => Math.Max(2, windowW - titleLen - (showClose ? closeW + 2 : 2)),
                _                      => 2
            };

            context.Draw(titleDisplay, origin.X + titleX, origin.Y, 1);
        }

        // 5. Render Close button in top border frame
        if (showClose && windowW >= closeW + 4) {
            var closeX = origin.X + windowW - closeW - 1;
            var closeY = origin.Y;

            context.Draw(new AnsiString(closeText, CloseButtonStyle.AsT), closeX, closeY, 1);

            context.RegisterHitTarget(
                this,
                new Rect2D(new Point2D(closeX, closeY), new Size2D(closeW, 1)),
                HitTestBehavior.OPAQUE,
                _ => OnClose?.Invoke()
            );
        }

        // 6. Child element layout: Child is the sole interior content of the window
        var contentBox = borderStyle.GetContentBox(new Size2D(windowW, windowH));
        var padding    = Padding.AsT.Resolve(new LayoutContext(contentBox.Size, context.Size));

        var innerOrigin = origin + contentBox.Lower + padding.Offset;
        var innerW      = Math.Max(0, contentBox.SizeX - padding.Horizontal);
        var innerH      = Math.Max(0, contentBox.SizeY - padding.Vertical);

        if (innerW <= 0 || innerH <= 0)
            return;

        var child = Child.AsT;

        if (child is not null)
            using (context.PushScope(innerOrigin, new Rect2D(Point2D.Zero, new Size2D(innerW, innerH)))) {
                child.Render(context, new Size2D(innerW, innerH));
            }
    }

    // =========================================================================
    //                            CONVENIENCE FACTORIES
    // =========================================================================

    /// <summary>
    ///     Creates an alert dialog popup window with a message and an [OK] action button.
    /// </summary>
    public static PopupWindow Alert(
        AnsiString    title,
        AnsiString    message,
        Action?       onOk        = null,
        string        okText      = "OK",
        IBorderStyle? borderStyle = null,
        Sizing        sizing      = default
    ) {
        var textElem = new Text(message);

        var okButton = Button.FromText(
            $" {okText} ",
            _ => onOk?.Invoke(),
            new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD),
            borderStyle: NKBorderStyle.GetNormal()
        );

        var body = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            children: new IElement[] {
                textElem,
                Flex.Item(okButton, alignSelf: FlexAlign.END)
            }
        );

        return new PopupWindow(
            body,
            title,
            onOk,
            borderStyle: borderStyle ?? NKBorderStyle.GetNormal(),
            sizing: sizing
        );
    }

    /// <summary>
    ///     Creates a confirmation dialog popup window with [Confirm] and [Cancel] action buttons.
    /// </summary>
    public static PopupWindow Confirm(
        AnsiString    title,
        AnsiString    message,
        Action?       onConfirm   = null,
        Action?       onCancel    = null,
        string        confirmText = "Confirm",
        string        cancelText  = "Cancel",
        IBorderStyle? borderStyle = null,
        Sizing        sizing      = default
    ) {
        var textElem = new Text(message);

        var cancelBtn = Button.FromText(
            $" {cancelText} ",
            _ => onCancel?.Invoke(),
            new NKStyle(NKColor.White),
            borderStyle: NKBorderStyle.GetNormal()
        );

        var confirmBtn = Button.FromText(
            $" {confirmText} ",
            _ => onConfirm?.Invoke(),
            new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD),
            borderStyle: NKBorderStyle.GetNormal()
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, confirmBtn }
        );

        var body = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            children: new IElement[] {
                textElem,
                Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH)
            }
        );

        return new PopupWindow(
            body,
            title,
            onCancel,
            borderStyle: borderStyle,
            sizing: sizing
        );
    }

    /// <summary>
    ///     Creates a prompt dialog popup window with a text input field and [Submit] and [Cancel]
    ///     action buttons.
    /// </summary>
    public static PopupWindow Prompt(
        AnsiString      title,
        AnsiString      message,
        Action<string>? onSubmit    = null,
        Action?         onCancel    = null,
        string          initialText = "",
        string          placeholder = "",
        string          submitText  = "Submit",
        string          cancelText  = "Cancel",
        IBorderStyle?   borderStyle = null,
        Sizing          sizing      = default
    ) {
        var textInput = new TextInput(
            initialText,
            placeholder,
            TextInputStyle.Underlined,
            onSubmit: t => onSubmit?.Invoke(t)
        );

        var cancelBtn = Button.FromText(
            $" {cancelText} ",
            _ => onCancel?.Invoke(),
            new NKStyle(NKColor.White),
            borderStyle: NKBorderStyle.GetBorderless()
        );

        var submitBtn = Button.FromText(
            $" {submitText} ",
            _ => onSubmit?.Invoke(textInput.Text.AsT),
            new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD),
            borderStyle: NKBorderStyle.GetBorderless()
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            justifyContent: JustifyContent.END,
            children: new IElement[] { cancelBtn, submitBtn }
        );

        var body = new Flex(
            direction: FlexDirection.COLUMN,
            gap: 1,
            children: new IElement[] {
                new Text(message),
                textInput,
                Flex.Item(btnRow, alignSelf: FlexAlign.STRETCH)
            }
        );

        return new PopupWindow(
            body,
            title,
            onCancel,
            borderStyle: borderStyle,
            sizing: sizing
        );
    }
}