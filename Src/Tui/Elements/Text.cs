// NeoKolors
// Copyright (c) krystof 2026

using Metriks;
using NeoKolors.Common;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Fonts;

namespace NeoKolors.Tui.Elements;

public class Text : IElement {

    public Bindable<AnsiString>            Content     { get; init; }
    public Bindable<IAsciiFont>            Font        { get; init; }
    public Bindable<TextRenderingOptions?> TextOptions { get; init; }
    public Bindable<NKAlign>               TextAlign   { get; init; }
    public Bindable<bool>                  Overflow    { get; init; }
    public Bindable<ZIndex>                ZIndex      { get; init; }
    public Bindable<Sizing>                Sizing      { get; init; }
    public Bindable<NKColor?>              Background  { get; init; }
    public Bindable<string?>               LinkUrl     { get; init; }

    public Text(
        Bindable<AnsiString>            content     = default,
        Bindable<IAsciiFont>            font        = default,
        Bindable<TextRenderingOptions?> textOptions = default,
        Bindable<NKAlign>               textAlign   = default,
        Bindable<bool>                  overflow    = default,
        Bindable<ZIndex>                zIndex      = default,
        Bindable<Sizing>                sizing      = default,
        Bindable<NKColor?>              background  = default,
        Bindable<string?>               linkUrl     = default
    ) {
        Content     = content;
        Font        = font;
        TextOptions = textOptions;
        TextAlign   = textAlign;
        Overflow    = overflow;
        ZIndex      = zIndex;
        Sizing      = sizing;
        Background  = background;
        LinkUrl     = linkUrl;
    }

    public void Render(RenderContext context, Size2D parent) {
        if (AnsiString.IsNullOrEmpty(Content))
            return;

        var font     = Font.AsT ?? new DefaultFont();
        var z        = ZIndex.AsT.GetValue(context.ZIndex);
        var overflow = Overflow.AsT;

        using var _         = overflow ? context.PushUnclipped() : default;
        using var linkScope = !string.IsNullOrEmpty(LinkUrl.AsT) ? context.PushLink(LinkUrl.AsT) : default;

        var bounds = new Rect2D(Point2D.Zero, parent);

        var layoutContext = new LayoutContext(parent, context.Size);
        var actualParent  = parent;
        var sizing        = Sizing.AsT;

        if (sizing != default)
            actualParent = sizing.ToSize(layoutContext, parent, false);

        var borderSize = new Size2D(
            Math.Max(0, actualParent.X),
            Math.Max(0, actualParent.Y)
        );

        var contentBox  = new Rect2D(Point2D.Zero, borderSize);
        var contentSize = new Size2D(contentBox.SizeX, contentBox.SizeY);

        var background = Background.AsT;

        if (background.HasValue && contentSize is { X: > 0, Y: > 0 })
            context.DrawRect(
                new AnsiChar(' ', new NKStyle(NKColor.Inherit, background.Value)),
                contentBox.LowerX,
                contentBox.LowerY,
                contentSize.X,
                contentSize.Y,
                0
            );

        if (TextOptions.AsT is not null)
            font.DrawString(
                Content,
                context,
                bounds,
                TextOptions!,
                z
            );
        else
            font.DrawString(
                Content,
                context,
                bounds,
                TextAlign.AsT.Horizontal,
                TextAlign.AsT.Vertical,
                overflow,
                z
            );
    }

    public Size2D Measure(LayoutContext context) {
        if (AnsiString.IsNullOrEmpty(Content))
            return Size2D.Zero;

        var font = Font.AsT ?? new DefaultFont();

        var contentSize = TextOptions.AsT is not null
            ? font.GetSize(Content, TextOptions.AsT)
            : font.GetSize(Content);

        var sizing = Sizing.AsT;

        return sizing != default ? sizing.ToSize(context, contentSize, true) : contentSize;
    }

    /// <summary>
    ///     Creates a styled <see cref="Text" /> element carrying an OSC 8 terminal hyperlink.
    /// </summary>
    /// <param name="url">The target hyperlink URL.</param>
    /// <param name="text">The visible label text. Defaults to <paramref name="url" /> if omitted.</param>
    /// <param name="style">Optional text style. Defaults to underlined cyan text.</param>
    /// <param name="textAlign">Optional text alignment.</param>
    public static Text Link(
        string   url,
        string?  text      = null,
        NKStyle? style     = null,
        NKAlign? textAlign = null
    ) {
        var linkStyle = style ?? new NKStyle(NKColor.Cyan, styles: NKTextStyles.UNDERLINE);
        var label     = string.IsNullOrEmpty(text) ? url : text;

        return new Text(
            new AnsiString(label, linkStyle),
            textAlign: textAlign ?? default,
            linkUrl: url
        );
    }

    public static implicit operator Text(string     text) => new(new AnsiString(text));
    public static implicit operator Text(AnsiString text) => new(text);
}