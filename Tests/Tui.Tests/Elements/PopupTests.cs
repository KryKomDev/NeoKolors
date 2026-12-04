// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class PopupTests {
    [Fact]
    public void Popup_WhenClosed_RendersOnlyChild() {
        var baseContent  = new Text(new AnsiString("BaseContent"));
        var popupContent = new Text(new AnsiString("PopupWindowContent"));

        var popup = new Popup(
            baseContent,
            popupContent,
            false
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        popup.Render(context, new Size2D(30, 10));

        // Child should be rendered
        Assert.Equal('B', canvas.Data[0, 0].Char);

        // Popup content should NOT be rendered anywhere
        var containsPopup = false;

        for (var y = 0; y < 10; y++)
        for (var x = 0; x < 30; x++)
            if (canvas.Data[x, y].Char == 'P')
                containsPopup = true;

        Assert.False(containsPopup);

        // No modal backdrop hit target registered
        var hits = hitMap.HitTest(new Point2D(5, 5));
        Assert.Empty(hits);
    }

    [Fact]
    public void Popup_WhenOpen_RendersChildAndOverlay() {
        var baseContent = new Text(new AnsiString("BaseContent"));

        var window = new PopupWindow(
            new Text(new AnsiString("HelloPopup")),
            new AnsiString("Dialog"),
            showShadow: false
        );

        var popup = new Popup(
            baseContent,
            window,
            true,
            dimBackground: false,
            placement: PopupPlacement.CENTER
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        popup.Render(context, new Size2D(30, 10));

        // Base content rendered
        Assert.Equal('B', canvas.Data[0, 0].Char);

        // Popup content rendered centered
        var foundH = false;

        for (var y = 0; y < 10; y++)
        for (var x = 0; x < 30; x++)
            if (canvas.Data[x, y].Char == 'H')
                foundH = true;

        Assert.True(foundH);
    }

    [Fact]
    public void Popup_Placement_Center_ComputesCenterOffset() {
        var baseContent = new Text(new AnsiString("Base"));

        var window = new PopupWindow(
            new Text(new AnsiString("Inner")),
            showShadow: false,
            sizing: new Sizing(Dimension.Chars(10), Dimension.Chars(4))
        );

        var popup = new Popup(
            baseContent,
            window,
            true,
            dimBackground: false,
            placement: PopupPlacement.CENTER
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        popup.Render(context, new Size2D(30, 10));

        // Expected centered X = (30 - 10) / 2 = 10, Y = (10 - 4) / 2 = 3
        // Window rounded border top-left is '╭' or '┌'
        var tlChar = canvas.Data[10, 3].Char;
        Assert.True(tlChar is '╭' or '┌');
    }

    [Fact]
    public void Popup_Placement_TopCenter_And_BottomCenter() {
        var baseContent = new Text(new AnsiString("Base"));

        var window = new PopupWindow(
            new Text(new AnsiString("Box")),
            showShadow: false,
            sizing: new Sizing(Dimension.Chars(10), Dimension.Chars(4))
        );

        // 1. Top Center
        var popupTop = new Popup(
            baseContent,
            window,
            true,
            dimBackground: false,
            placement: PopupPlacement.TOP_CENTER
        );

        using var canvasTop  = new NKCharCanvas(30, 10);
        var       contextTop = new RenderContext(canvasTop);
        popupTop.Render(contextTop, new Size2D(30, 10));
        Assert.True(canvasTop.Data[10, 0].Char is '╭' or '┌');

        // 2. Bottom Center
        var popupBottom = new Popup(
            baseContent,
            window,
            true,
            dimBackground: false,
            placement: PopupPlacement.BOTTOM_CENTER
        );

        using var canvasBottom  = new NKCharCanvas(30, 10);
        var       contextBottom = new RenderContext(canvasBottom);
        popupBottom.Render(contextBottom, new Size2D(30, 10));

        // Y = 10 - 4 = 6
        Assert.True(canvasBottom.Data[10, 6].Char is '╭' or '┌');
    }

    [Fact]
    public void Popup_ModalBackdrop_RegistersOpaqueHitTarget() {
        var baseContent = new Text(new AnsiString("Base"));

        var window = new PopupWindow(
            new Text(new AnsiString("Box")),
            sizing: new Sizing(Dimension.Chars(10), Dimension.Chars(4))
        );

        var popup = new Popup(
            baseContent,
            window,
            true,
            isModal: true
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        popup.Render(context, new Size2D(30, 10));

        // Click outside the window (e.g. at (0, 0))
        var hits        = hitMap.HitTest(new Point2D(0, 0));
        var backdropHit = Assert.Single(hits);
        Assert.Equal(HitTestBehavior.OPAQUE, backdropHit.Behavior);
        Assert.Equal(ZLayers.MODAL,          backdropHit.ZIndex);
    }

    [Fact]
    public void Popup_CloseOnClickOutside_DismissesPopup() {
        var closed = false;

        var popup = new Popup(
            new Text(new AnsiString("Base")),
            new Text(new AnsiString("Modal")),
            true,
            isModal: true,
            closeOnClickOutside: true,
            onClose: () => closed = true
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        popup.Render(context, new Size2D(30, 10));

        var hits   = hitMap.HitTest(new Point2D(0, 0));
        var target = Assert.Single(hits);
        Assert.NotNull(target.OnClick);

        target.OnClick(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(0, 0),
                new Point2D(0, 0),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                target.Element
            )
        );

        Assert.True(closed);
        Assert.False(popup.IsOpen.AsT);
    }

    [Fact]
    public void PopupWindow_RendersTitleAndCloseButton() {
        var window = new PopupWindow(
            new Text(new AnsiString("BodyText")),
            new AnsiString("MyTitle"),
            showCloseButton: true,
            closeButtonText: "[X]",
            showShadow: false,
            sizing: new Sizing(Dimension.Chars(20), Dimension.Chars(5))
        );

        using var canvas  = new NKCharCanvas(20, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        window.Render(context, new Size2D(20, 5));

        // Top line should have title at left: e.g. " MyTitle "
        Assert.Equal('M', canvas.Data[3, 0].Char);
        Assert.Equal('y', canvas.Data[4, 0].Char);
        Assert.Equal('T', canvas.Data[5, 0].Char);

        // Top line should have close button "[X]" at right: 20 - 3 - 1 = 16..18
        Assert.Equal('[', canvas.Data[16, 0].Char);
        Assert.Equal('X', canvas.Data[17, 0].Char);
        Assert.Equal(']', canvas.Data[18, 0].Char);

        // Interactive hit target for close button
        var hits = hitMap.HitTest(new Point2D(17, 0));
        Assert.Contains(hits, h => h.OnClick != null);
    }

    [Fact]
    public void PopupWindow_CloseButton_Click_TriggersOnClose() {
        var closed = false;

        var window = new PopupWindow(
            new Text(new AnsiString("Body")),
            showCloseButton: true,
            closeButtonText: "[X]",
            showShadow: false,
            sizing: new Sizing(Dimension.Chars(20), Dimension.Chars(5)),
            onClose: () => closed = true
        );

        using var canvas  = new NKCharCanvas(20, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        window.Render(context, new Size2D(20, 5));

        var hits   = hitMap.HitTest(new Point2D(17, 0));
        var target = Assert.Single(hits, h => h.OnClick != null);

        target.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(17, 0),
                new Point2D(1,  0),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                target.Element
            )
        );

        Assert.True(closed);
    }

    [Fact]
    public void PopupWindow_RendersDropShadow() {
        var window = new PopupWindow(
            new Text(new AnsiString("Body")),
            showShadow: true,
            shadowChar: '░',
            sizing: new Sizing(Dimension.Chars(10), Dimension.Chars(5))
        );

        using var canvas  = new NKCharCanvas(12, 7);
        var       context = new RenderContext(canvas);

        window.Render(context, new Size2D(10, 5));

        // Window size with shadow=true will be width 9, height 4
        // Right shadow at x = 9, y = 1..4
        Assert.Equal('░', canvas.Data[9, 1].Char);
        Assert.Equal('░', canvas.Data[9, 2].Char);
        Assert.Equal('░', canvas.Data[9, 4].Char);

        // Bottom shadow at y = 4, x = 2..9
        Assert.Equal('░', canvas.Data[2, 4].Char);
        Assert.Equal('░', canvas.Data[5, 4].Char);
    }

    [Fact]
    public void PopupWindow_Alert_CreatesConfiguredAlertWindow() {
        var okClicked = false;

        var alert = PopupWindow.Alert(
            new AnsiString("Warning"),
            new AnsiString("Disk Full!"),
            () => okClicked = true,
            "Acknowledge",
            sizing: new Sizing(Dimension.Chars(26), Dimension.Chars(7))
        );

        using var canvas  = new NKCharCanvas(26, 7);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        alert.Render(context, new Size2D(26, 7));

        // Message text should be rendered
        var foundD = false;

        for (var y = 1; y < 4; y++)
        for (var x = 1; x < 24; x++)
            if (canvas.Data[x, y].Char == 'D')
                foundD = true;

        Assert.True(foundD);

        // OK button should be rendered and clickable
        var hits      = hitMap.HitTest(new Point2D(20, 4));
        var buttonHit = Assert.Single(hits, h => h.OnClick != null);

        buttonHit.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(20, 4),
                new Point2D(2,  0),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                buttonHit.Element
            )
        );

        Assert.True(okClicked);
    }

    [Fact]
    public void PopupWindow_Confirm_ActionButtonsTriggerCallbacks() {
        var confirmed = false;
        var cancelled = false;

        var confirmDialog = PopupWindow.Confirm(
            new AnsiString("Confirm"),
            new AnsiString("Are you sure?"),
            () => confirmed = true,
            () => cancelled = true,
            "Yes",
            "No",
            sizing: new Sizing(Dimension.Chars(26), Dimension.Chars(7))
        );

        using var canvas  = new NKCharCanvas(26, 7);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        confirmDialog.Render(context, new Size2D(26, 7));

        // There should be action buttons registered
        var hitsConfirm = hitMap.HitTest(new Point2D(20, 4));
        Assert.NotEmpty(hitsConfirm);
        var confirmBtn = hitsConfirm.First(h => h.OnClick != null);

        confirmBtn.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(20, 4),
                new Point2D(1,  0),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                confirmBtn.Element
            )
        );

        Assert.True(confirmed);
        Assert.False(cancelled);
    }

    [Fact]
    public void PopupWindow_Prompt_SubmitsInputText() {
        string? submittedText = null;

        var prompt = PopupWindow.Prompt(
            new AnsiString("Rename"),
            new AnsiString("New Name:"),
            val => submittedText = val,
            initialText: "MyFile.txt",
            submitText: "Save",
            sizing: new Sizing(Dimension.Chars(30), Dimension.Chars(8))
        );

        using var canvas  = new NKCharCanvas(30, 8);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        prompt.Render(context, new Size2D(30, 8));

        // Submit button should be rendered and clickable
        var hits      = hitMap.HitTest(new Point2D(25, 5));
        var submitHit = Assert.Single(hits, h => h.OnClick != null);

        submitHit.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(25, 5),
                new Point2D(1,  0),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                submitHit.Element
            )
        );

        Assert.Equal("MyFile.txt", submittedText);
    }

    [Fact]
    public void PopupWindow_ChildIsSoleContent_NoDividerOrHardcodedActions() {
        var child = new Text(new AnsiString("SoleChildContent"));

        var window = new PopupWindow(
            child,
            new AnsiString("Title"),
            showCloseButton: false,
            showShadow: false,
            sizing: new Sizing(Dimension.Chars(20), Dimension.Chars(5))
        );

        using var canvas  = new NKCharCanvas(20, 5);
        var       context = new RenderContext(canvas);

        window.Render(context, new Size2D(20, 5));

        // Ensure child content is rendered
        Assert.Equal('S', canvas.Data[2, 1].Char);
        Assert.Equal('o', canvas.Data[3, 1].Char);

        // Ensure no horizontal divider line ('─') is drawn across the interior
        for (var y = 1; y < 4; y++) {
            var dividerCount = 0;

            for (var x = 1; x < 19; x++)
                if (canvas.Data[x, y].Char == '─')
                    dividerCount++;

            Assert.True(dividerCount == 0, $"Expected no divider line at row {y}");
        }
    }

    [Fact]
    public void Popup_BackdropEffect_Dim_RGB_PreservesCharactersAndDarkensColors() {
        var baseContent  = new Text(new AnsiString("BaseContent", new NKStyle(NKColor.FromRgb(200, 100, 50))));
        var popupContent = new Text(new AnsiString("P"));

        var popup = new Popup(
            baseContent,
            popupContent,
            true,
            backdropEffect: PopupBackdropEffect.DIM,
            dimFactor: 0.5f,
            placement: PopupPlacement.MANUAL,
            position: new Point2D(20, 20)
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       context = new RenderContext(canvas);

        popup.Render(context, new Size2D(30, 10));

        // Base characters MUST be preserved (non-destructive)
        var cell = canvas.Data[0, 0];
        Assert.Equal('B', cell.Char);
        Assert.True(cell.Style.FColor.IsRgb);

        var (r, g, b) = cell.Style.FColor.ToRgbComponents();

        // Red component was 200, blended 50% toward 10 -> around 105
        Assert.True(r < 200, $"Expected R < 200, but got {r}");
        Assert.True(g < 100, $"Expected G < 100, but got {g}");
    }

    [Fact]
    public void Popup_BackdropEffect_Dim_Palette_QueriesAndBlendsRgb() {
        var baseContent  = new Text(new AnsiString("Hello", new NKStyle(NKConsoleColor.RED)));
        var popupContent = new Text(new AnsiString("P"));

        var popup = new Popup(
            baseContent,
            popupContent,
            true,
            backdropEffect: PopupBackdropEffect.DIM,
            dimFactor: 0.5f,
            dimPaletteAsRgb: true,
            placement: PopupPlacement.MANUAL,
            position: new Point2D(20, 20)
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       context = new RenderContext(canvas);

        popup.Render(context, new Size2D(30, 10));

        var cell = canvas.Data[0, 0];
        Assert.Equal('H', cell.Char);

        // Palette color was resolved to TrueColor RGB and scaled smoothly
        Assert.True(cell.Style.FColor.IsRgb);
        var (r, _, _) = cell.Style.FColor.ToRgbComponents();

        // Bright red Campbell is 0xe7 (231), 50% blend toward 10 -> ~120
        Assert.True(r < 200, $"Expected R < 200, but got {r}");
    }

    [Fact]
    public void Popup_BackdropEffect_Faint_AppliesFaintOnly() {
        var baseContent  = new Text(new AnsiString("FaintCheck", new NKStyle(NKColor.FromRgb(200, 200, 200))));
        var popupContent = new Text(new AnsiString("P"));

        var popup = new Popup(
            baseContent,
            popupContent,
            true,
            backdropEffect: PopupBackdropEffect.FAINT,
            placement: PopupPlacement.MANUAL,
            position: new Point2D(20, 20)
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       context = new RenderContext(canvas);

        popup.Render(context, new Size2D(30, 10));

        var cell = canvas.Data[0, 0];
        Assert.Equal('F', cell.Char);
        Assert.True(cell.Style.Styles.HasFlag(NKTextStyles.FAINT));
    }

    [Fact]
    public void Popup_BackdropEffect_Dither_AppliesCheckerboardPattern() {
        var baseContent  = new Text(new AnsiString("ABCDEFGH"));
        var popupContent = new Text(new AnsiString("P"));

        var popup = new Popup(
            baseContent,
            popupContent,
            true,
            backdropEffect: PopupBackdropEffect.DITHER,
            scrimChar: '░',
            placement: PopupPlacement.MANUAL,
            position: new Point2D(20, 20)
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       context = new RenderContext(canvas);

        popup.Render(context, new Size2D(30, 10));

        // (0,0) is even -> dimmed original cell
        Assert.Equal('A', canvas.Data[0, 0].Char);

        // (1,0) is odd -> dither char '░'
        Assert.Equal('░', canvas.Data[1, 0].Char);
    }

    [Fact]
    public void Popup_BackdropEffect_Solid_OverwritesCells() {
        var baseContent  = new Text(new AnsiString("SolidCheck"));
        var popupContent = new Text(new AnsiString("P"));

        var popup = new Popup(
            baseContent,
            popupContent,
            true,
            backdropEffect: PopupBackdropEffect.SOLID,
            scrimChar: ' ',
            placement: PopupPlacement.MANUAL,
            position: new Point2D(20, 20)
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       context = new RenderContext(canvas);

        popup.Render(context, new Size2D(30, 10));

        // SOLID overwrites all cells with scrimChar
        Assert.Equal(' ', canvas.Data[0, 0].Char);
    }

    [Fact]
    public void Popup_BackdropEffect_None_LeavesBackgroundUntouched() {
        var baseContent  = new Text(new AnsiString("Untouched", new NKStyle(NKColor.FromRgb(123, 123, 123))));
        var popupContent = new Text(new AnsiString("P"));

        var popup = new Popup(
            baseContent,
            popupContent,
            true,
            backdropEffect: PopupBackdropEffect.NONE,
            placement: PopupPlacement.MANUAL,
            position: new Point2D(20, 20)
        );

        using var canvas  = new NKCharCanvas(30, 10);
        var       context = new RenderContext(canvas);

        popup.Render(context, new Size2D(30, 10));

        var cell = canvas.Data[0, 0];
        Assert.Equal('U', cell.Char);
        var (r, g, b) = cell.Style.FColor.ToRgbComponents();
        Assert.Equal(123, r);
        Assert.Equal(123, g);
        Assert.Equal(123, b);
    }

    [Fact]
    public void PopupWindow_ConfirmExit_SelectionGroup_TraversesAndHighlightsButtons() {
        var modalBg        = NKColor.DarkRed;
        var normalText     = NKColor.White;
        var normalStyle    = new NKStyle(normalText, NKColor.Inherit);
        var highlightStyle = new NKStyle(modalBg,    normalText);

        var mnemonicStyle = NKStyle.Inherit with {
            Styles = NKTextStyles.UNDERLINE,
            InheritedStyles = ~NKTextStyles.UNDERLINE
        };

        var saveClicked    = false;
        var discardClicked = false;
        var cancelClicked  = false;

        var saveBtn = Button.FromText(
            new AnsiString("[Save]", [new AnsiString.StyleMarker(1, mnemonicStyle), new AnsiString.StyleMarker(2, NKStyle.Inherit)]),
            _ => saveClicked = true,
            normalStyle,
            highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless()
        );

        var discardBtn = Button.FromText(
            new AnsiString("[Don't save]", [new AnsiString.StyleMarker(1, mnemonicStyle), new AnsiString.StyleMarker(2, NKStyle.Inherit)]),
            _ => discardClicked = true,
            normalStyle,
            highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless()
        );

        var cancelBtn = Button.FromText(
            new AnsiString("[Cancel]", [new AnsiString.StyleMarker(1, mnemonicStyle), new AnsiString.StyleMarker(2, NKStyle.Inherit)]),
            _ => cancelClicked = true,
            normalStyle,
            highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless()
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            justifyContent: JustifyContent.CENTER,
            children: new IElement[] { saveBtn, discardBtn, cancelBtn }
        );

        var group = new SelectionGroup(btnRow, [saveBtn, discardBtn, cancelBtn]) {
            Orientation      = SelectionOrientation.HORIZONTAL,
            WrapNavigation   = true,
            HighlightedIndex = 0
        };

        var modal = new PopupWindow(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 1,
                children: new IElement[] {
                    new Text(new AnsiString("You have unsaved changes.")),
                    Flex.Item(group, alignSelf: FlexAlign.STRETCH)
                }
            ),
            new AnsiString("Unsaved Changes"),
            background: NKColor.DarkRed,
            borderStyle: NKBorderStyle.GetNormal(new NKStyle(NKColor.White)),
            padding: new Spacing(1, 2),
            sizing: new Sizing(Dimension.Chars(52), default)
        );

        // Initially index 0 (saveBtn) is highlighted
        Assert.True(saveBtn.IsHighlighted);
        Assert.False(discardBtn.IsHighlighted);
        Assert.False(cancelBtn.IsHighlighted);

        using var canvas  = new NKCharCanvas(52, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        modal.Render(context, new Size2D(52, 10));

        // When saveBtn is highlighted:
        // - 'S' in "[Save]" must have inverted colors: BColor = White, FColor = DarkRed
        // - 'D' in "[Don't save]" must have normal colors: BColor = DarkRed, FColor = White
        var foundSaveChar    = false;
        var foundDiscardChar = false;

        for (var y = 0; y < 10; y++)
        for (var x = 0; x < 52; x++) {
            var cell = canvas.Data[x, y];

            if (cell.Char == 'S') {
                Assert.Equal(normalText, cell.Style.BColor);
                Assert.Equal(modalBg,    cell.Style.FColor);
                foundSaveChar = true;
            }
            else if (cell.Char == 'D') {
                Assert.Equal(modalBg,    cell.Style.BColor);
                Assert.Equal(normalText, cell.Style.FColor);
                foundDiscardChar = true;
            }
        }

        Assert.True(foundSaveChar);
        Assert.True(foundDiscardChar);

        // Traverse to next (discardBtn)
        group.MoveHighlight(FocusDirection.RIGHT);
        Assert.False(saveBtn.IsHighlighted);
        Assert.True(discardBtn.IsHighlighted);
        Assert.False(cancelBtn.IsHighlighted);

        // Re-render and verify inversion switched to discardBtn
        canvas.Clean();
        modal.Render(context, new Size2D(52, 10));

        foundSaveChar    = false;
        foundDiscardChar = false;

        for (var y = 0; y < 10; y++)
        for (var x = 0; x < 52; x++) {
            var cell = canvas.Data[x, y];

            if (cell.Char == 'S') {
                Assert.Equal(modalBg,    cell.Style.BColor);
                Assert.Equal(normalText, cell.Style.FColor);
                foundSaveChar = true;
            }
            else if (cell.Char == 'D') {
                Assert.Equal(normalText, cell.Style.BColor);
                Assert.Equal(modalBg,    cell.Style.FColor);
                foundDiscardChar = true;
            }
        }

        Assert.True(foundSaveChar);
        Assert.True(foundDiscardChar);

        // Traverse to next (cancelBtn)
        group.MoveHighlight(FocusDirection.RIGHT);
        Assert.False(saveBtn.IsHighlighted);
        Assert.False(discardBtn.IsHighlighted);
        Assert.True(cancelBtn.IsHighlighted);

        // Wrap around back to saveBtn
        group.MoveHighlight(FocusDirection.RIGHT);
        Assert.True(saveBtn.IsHighlighted);
        Assert.False(discardBtn.IsHighlighted);
        Assert.False(cancelBtn.IsHighlighted);

        // Move previous (wrap to cancelBtn)
        group.MoveHighlight(FocusDirection.LEFT);
        Assert.False(saveBtn.IsHighlighted);
        Assert.False(discardBtn.IsHighlighted);
        Assert.True(cancelBtn.IsHighlighted);

        // Submit highlighted cancelBtn
        group.HandleKey(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r'));
        Assert.True(cancelClicked);
        Assert.False(saveClicked);
        Assert.False(discardClicked);
    }

    [Fact]
    public void AboutModal_SelectionGroup_And_CloseAction_WorksAsExpected() {
        var modalOpen = true;

        var normalStyle    = new NKStyle(NKColor.White, NKColor.Inherit);
        var highlightStyle = new NKStyle(NKColor.Black, NKColor.Cyan, NKTextStyles.BOLD);

        var okBtn = new Button(
            new Text(new AnsiString(" [ OK ] ")),
            _ => modalOpen = false,
            normalStyle,
            highlightStyle,
            focusStyle: highlightStyle,
            borderStyle: NKBorderStyle.GetBorderless()
        );

        var btnRow = new Flex(
            direction: FlexDirection.ROW,
            justifyContent: JustifyContent.CENTER,
            children: new IElement[] { okBtn }
        );

        var buttons = new SelectionGroup(btnRow, [okBtn]) {
            HighlightedIndex = 0
        };

        var window = new PopupWindow(
            buttons,
            new AnsiString("About NKFont"),
            () => modalOpen = false,
            sizing: new Sizing(Dimension.Chars(40), Dimension.Chars(10))
        );

        // Initially okBtn is highlighted via SelectionGroup
        Assert.True(okBtn.IsHighlighted);

        // Activating enter on SelectionGroup invokes okBtn click
        var enterHandled = buttons.HandleKey(new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r'));
        Assert.True(enterHandled);
        Assert.False(modalOpen);

        // Reset and test PopupWindow OnClose
        modalOpen = true;
        window.OnClose?.Invoke();
        Assert.False(modalOpen);
    }

    [Fact]
    public void Popup_PercentSizing_PopupWindow_RemainsSymmetricallyCentered() {
        var baseContent = new Text(new AnsiString("Base"));

        var window = new PopupWindow(
            new Text(new AnsiString("Centered Body")),
            new AnsiString("Open Font Project"),
            borderStyle: NKBorderStyle.GetNormal(),
            showShadow: false,
            sizing: new Sizing(Dimension.Percent(80), Dimension.Percent(60))
        );

        var popup = new Popup(
            baseContent,
            window,
            true,
            dimBackground: false,
            placement: PopupPlacement.CENTER
        );

        using var canvas  = new NKCharCanvas(100, 30);
        var       context = new RenderContext(canvas);
        popup.Render(context, new Size2D(100, 30));

        // 80% of 100 = 80 wide -> X = 10..89 (left=10, right=10)
        // 60% of 30 = 18 high -> Y = 6..23 (top=6, bottom=6)
        Assert.Equal('┌', canvas.Data[10, 6].Char);
        Assert.Equal('┐', canvas.Data[89, 6].Char);
        Assert.Equal('└', canvas.Data[10, 23].Char);
        Assert.Equal('┘', canvas.Data[89, 23].Char);
    }
}