// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class LinkTests {
    private const string TEST_URL = "https://github.com/KryKomDev/NeoKolors";

    [Fact]
    public void TextLink_MeasuresAndRendersCellsWithLinkUrl() {
        var textLink = Text.Link(TEST_URL, "NeoKolors");
        var size     = textLink.Measure(new LayoutContext(new Size2D(40, 5), new Size2D(40, 5)));

        Assert.Equal(9, size.X);
        Assert.Equal(1, size.Y);

        using var canvas  = new NKCharCanvas(20, 3);
        var       context = new RenderContext(canvas);
        textLink.Render(context, size);

        for (var x = 0; x < 9; x++) {
            Assert.Equal("NeoKolors"[x], canvas.Data[x, 0].Char);
            Assert.Equal(TEST_URL,       canvas.Data[x, 0].LinkUrl);
            Assert.True(canvas.Data[x, 0].Style.Styles.HasFlag(NKTextStyles.UNDERLINE));
            Assert.Equal(NKColor.Cyan, canvas.Data[x, 0].Style.FColor);
        }

        Assert.Null(canvas.Data[9, 0].LinkUrl);
    }

    [Fact]
    public void ButtonLink_RendersLinkCells_AndActivatesViaKeyboardAndMouse() {
        var clickedCount = 0;

        var btnLink = Button.Link(
            TEST_URL,
            "Docs",
            _ => clickedCount++,
            autoOpen: false
        );

        var size = btnLink.Measure(new LayoutContext(new Size2D(40, 5), new Size2D(40, 5)));
        Assert.Equal(4, size.X);
        Assert.Equal(1, size.Y);

        using var canvas  = new NKCharCanvas(20, 3);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);
        btnLink.Render(context, size);

        for (var x = 0; x < 4; x++) {
            Assert.Equal("Docs"[x], canvas.Data[x, 0].Char);
            Assert.Equal(TEST_URL,  canvas.Data[x, 0].LinkUrl);
        }

        // Mouse click hit test
        var hits   = hitMap.HitTest(new Point2D(1, 0));
        var target = Assert.Single(hits, h => h.OnClick != null);

        target.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(1, 0),
                new Point2D(1, 0),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                target.Element
            )
        );

        Assert.Equal(1, clickedCount);

        // Keyboard Enter activation
        var dispatcher = new ElementsKeyboardDispatcher { RootElement = btnLink };
        dispatcher.SetFocus(btnLink);
        Assert.True(btnLink.HasFocus);

        var handled = dispatcher.Dispatch(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r', true));
        Assert.True(handled);
        Assert.Equal(2, clickedCount);
    }

    [Fact]
    public void LinkElement_RendersOsc8Cells_TransitionsFocusAndHoverStyles_AndActivates() {
        var clicked = false;

        var link = new Link(
            TEST_URL,
            "Visit Repo",
            _ => clicked = true,
            autoOpen: false
        );

        var size = link.Measure(new LayoutContext(new Size2D(40, 5), new Size2D(40, 5)));
        Assert.Equal(10, size.X);
        Assert.Equal(1,  size.Y);

        using var canvas  = new NKCharCanvas(20, 3);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        // 1. Normal render
        link.Render(context, size);
        Assert.Equal(NKColor.Cyan, canvas.Data[0, 0].Style.FColor);
        Assert.True(canvas.Data[0, 0].Style.Styles.HasFlag(NKTextStyles.UNDERLINE));

        for (var x = 0; x < 10; x++) {
            Assert.Equal("Visit Repo"[x], canvas.Data[x, 0].Char);
            Assert.Equal(TEST_URL,        canvas.Data[x, 0].LinkUrl);
        }

        // 2. Focus state render
        link.Focus();
        Assert.True(link.HasFocus);
        Assert.True(link.IsHighlighted);
        canvas.Clean();
        link.Render(context, size);
        Assert.Equal(NKColor.Black, canvas.Data[0, 0].Style.FColor);
        Assert.Equal(NKColor.Cyan,  canvas.Data[0, 0].Style.BColor);

        // 3. Keyboard Enter activates link
        var handled = link.HandleKey(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r', true));
        Assert.True(handled);
        Assert.True(clicked);
    }

    [Fact]
    public void LinkElement_DefaultsLabelToUrl_WhenTextIsNull() {
        var link = new Link(TEST_URL, autoOpen: false);
        var size = link.Measure(new LayoutContext(new Size2D(80, 5), new Size2D(80, 5)));
        Assert.Equal(TEST_URL.Length, size.X);
        Assert.Equal(1,               size.Y);
    }
}