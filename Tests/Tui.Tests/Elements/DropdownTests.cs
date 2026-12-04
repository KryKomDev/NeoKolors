// NeoKolors.Test
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements.Tests;

public class DropdownTests {
    [Fact]
    public void DropdownButton_Measure_WithAndWithoutArrow() {
        var btnWithArrow = new DropdownButton("Options") { ShowArrow = true };
        var btnNoArrow   = new DropdownButton("Options") { ShowArrow = false };

        var sizeWith = btnWithArrow.Measure(new LayoutContext(new Size2D(80, 24), new Size2D(80, 24)));
        var sizeNo   = btnNoArrow.Measure(new LayoutContext(new Size2D(80,   24), new Size2D(80, 24)));

        // Without arrow should be 2 characters narrower (omits ' ' + arrow)
        Assert.Equal(sizeWith.X - 2, sizeNo.X);
    }

    [Fact]
    public void DropdownButton_Render_ClosedAndOpen_RendersAppropriateArrow() {
        var button = new DropdownButton("Actions");

        using var canvas  = new NKCharCanvas(15, 3);
        var       context = new RenderContext(canvas);

        // 1. Closed state
        button.Render(context, new Size2D(15, 3));

        var hasClosedArrow = false;

        for (var x = 0; x < 15; x++)
            if (canvas.Data[x, 1].Char == '▼')
                hasClosedArrow = true;

        Assert.True(hasClosedArrow);

        // 2. Open state
        button.IsOpen.Set(true);
        canvas.Clean();
        button.Render(context, new Size2D(15, 3));

        var hasOpenArrow = false;

        for (var x = 0; x < 15; x++)
            if (canvas.Data[x, 1].Char == '▲')
                hasOpenArrow = true;

        Assert.True(hasOpenArrow);

        // 3. Without arrow
        var noArrowBtn = new DropdownButton("Actions") { ShowArrow = false };
        canvas.Clean();
        noArrowBtn.Render(context, new Size2D(15, 3));

        var hasAnyArrow = false;

        for (var x = 0; x < 15; x++)
            if (canvas.Data[x, 1].Char is '▼' or '▲')
                hasAnyArrow = true;

        Assert.False(hasAnyArrow);
    }

    [Fact]
    public void DropdownButton_Click_TogglesIsOpen() {
        var clicked = false;

        var button = new DropdownButton("Menu") {
            OnClick = (Action<ElementMouseEventArgs>)(_ => clicked = true)
        };

        Assert.False(button.IsOpen.AsT);

        using var canvas  = new NKCharCanvas(15, 3);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        button.Render(context, new Size2D(15, 3));

        var hits = hitMap.HitTest(new Point2D(2, 1));
        Assert.NotEmpty(hits);

        var target = hits[0];
        Assert.NotNull(target.OnClick);

        // Click to open
        target.OnClick(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(2, 1),
                new Point2D(2, 1),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                button
            )
        );

        Assert.True(button.IsOpen.AsT);
        Assert.True(clicked);

        // Click to close
        target.OnClick(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(2, 1),
                new Point2D(2, 1),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                button
            )
        );

        Assert.False(button.IsOpen.AsT);
    }

    [Fact]
    public void Dropdown_Inactive_RendersOnlyChild() {
        var trigger = Button.FromText("Trigger");
        var menu    = new Border(new Text(new AnsiString("SECRET_MENU")));

        var dropdown = new Dropdown(trigger, menu);
        Assert.False(dropdown.IsOpen.AsT);

        using var canvas  = new NKCharCanvas(20, 10);
        var       context = new RenderContext(canvas);

        dropdown.Render(context, new Size2D(12, 3));

        // Trigger should be rendered
        Assert.Equal('T', canvas.Data[2, 1].Char);

        // Menu content should NOT be rendered anywhere on canvas
        for (var x = 0; x < 20; x++)
        for (var y = 0; y < 10; y++)
            Assert.NotEqual('S', canvas.Data[x, y].Char);
    }

    [Fact]
    public void Dropdown_Active_RendersChildAndElevatedMenu() {
        var trigger = Button.FromText("Trigger");

        var menu = new Border(
            new Text(new AnsiString("MENU_ITEM")),
            style: NKBorderStyle.GetNormal(),
            padding: new Spacing(0, 1)
        );

        var dropdown = new Dropdown(trigger, menu) {
            IsOpen = true
        };

        using var canvas  = new NKCharCanvas(20, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        dropdown.Render(context, new Size2D(12, 3));

        // Trigger rendered on rows 0..2
        Assert.Equal('T', canvas.Data[2, 1].Char);

        // Menu rendered below trigger (rows 3..5)
        // Hit-test on row 4 should find menu hit target
        Assert.Equal('M', canvas.Data[2, 4].Char);
        Assert.Equal('E', canvas.Data[3, 4].Char);
        Assert.Equal('N', canvas.Data[4, 4].Char);
        Assert.Equal('U', canvas.Data[5, 4].Char);
    }

    [Fact]
    public void Dropdown_ClickOutside_BackdropDismisses() {
        var trigger = new DropdownButton("Select");
        var menu    = new Border(new Text(new AnsiString("POPUP")));

        var dropdown = new Dropdown(trigger, menu) {
            IsOpen = true
        };

        using var canvas  = new NKCharCanvas(30, 15);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        dropdown.Render(context, new Size2D(12, 3));

        // Click outside at far corner (28, 14)
        var hitsAtCorner = hitMap.HitTest(new Point2D(28, 14));
        var backdrop     = hitsAtCorner.FirstOrDefault(h => Equals(h.Element, "Dropdown_Backdrop"));
        Assert.NotNull(backdrop);
        Assert.NotNull(backdrop.OnClick);

        backdrop.OnClick(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(28, 14),
                new Point2D(28, 14),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                null
            )
        );

        Assert.False(dropdown.IsOpen.AsT);
        Assert.False(trigger.IsOpen.AsT); // Shares state!
    }

    [Fact]
    public void Dropdown_SmartPlacement_FlipsAboveWhenNearBottom() {
        var trigger = new DropdownButton("Click");

        var menu = new Border(
            new Text(new AnsiString("UPPER")),
            style: NKBorderStyle.GetNormal(),
            padding: new Spacing(0, 1)
        );

        var dropdown = new Dropdown(trigger, menu) {
            IsOpen = true
        };

        // Canvas height 7, trigger at y = 4 (rows 4, 5, 6)
        // Room below is 0 -> menu MUST flip above trigger (rows 1, 2, 3)
        using var canvas  = new NKCharCanvas(20, 7);
        var       context = new RenderContext(canvas);

        using (context.PushOffset(0, 4)) {
            dropdown.Render(context, new Size2D(12, 3));
        }

        // Trigger is at row 5
        Assert.Equal('C', canvas.Data[2, 5].Char);

        // Flipped menu content 'U', 'P', 'P', 'E', 'R' is at row 2
        Assert.Equal('U', canvas.Data[2, 2].Char);
        Assert.Equal('P', canvas.Data[3, 2].Char);
    }

    [Fact]
    public void Dropdown_Integrated_ButtonTogglesMenu() {
        var button         = new DropdownButton("Open Menu");
        var actionExecuted = false;

        var menu = new Border(
            Button.FromText(
                "Action 1",
                _ => {
                    actionExecuted = true;
                    button.IsOpen.Set(false);
                }
            )
        );

        var dropdown = new Dropdown(button, menu);

        using var canvas  = new NKCharCanvas(25, 12);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        // Initial render: closed
        dropdown.Render(context, new Size2D(15, 3));
        Assert.False(button.IsOpen.AsT);
        Assert.False(dropdown.IsOpen.AsT);

        // Click button
        var buttonHits = hitMap.HitTest(new Point2D(2, 1));

        buttonHits[0].OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(2, 1),
                new Point2D(2, 1),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                button
            )
        );

        // Now open!
        Assert.True(button.IsOpen.AsT);
        Assert.True(dropdown.IsOpen.AsT);

        // Re-render: menu is active
        var hitMapOpen  = new HitMap();
        var contextOpen = new RenderContext(canvas, hitMapOpen);
        dropdown.Render(contextOpen, new Size2D(15, 3));

        // Menu action button is at row 4
        var menuHits     = hitMapOpen.HitTest(new Point2D(3, 4));
        var actionButton = menuHits.FirstOrDefault(h => h.OnClick != null && !Equals(h.Element, "Dropdown_Backdrop"));
        Assert.NotNull(actionButton);

        // Click action button
        actionButton.OnClick!(
            new ElementMouseEventArgs(
                MouseButton.LEFT,
                new Point2D(3, 4),
                new Point2D(3, 4),
                KeyModifiers.NONE,
                false,
                true,
                true,
                false,
                false,
                actionButton.Element
            )
        );

        Assert.True(actionExecuted);
        Assert.False(button.IsOpen.AsT);
        Assert.False(dropdown.IsOpen.AsT);
    }

    [Fact]
    public void Dropdown_InHeaderTopBar_RendersMenu() {
        var fileBtn = new DropdownButton("File") {
            BorderStyle = NKBorderStyle.GetBorderless(),
            ShowArrow   = false
        };

        var fileMenu = new Border(
            new Flex(
                new Text(new AnsiString("New             Ctrl+N")),
                new Text(new AnsiString("Open            Ctrl+O"))
            ) { Direction = FlexDirection.COLUMN },
            style: NKBorderStyle.GetNormal()
        );

        var file = new Dropdown(fileBtn, fileMenu) {
            IsOpen = true
        };

        var topBar = new Flex(
            direction: FlexDirection.ROW,
            gap: 1,
            alignItems: FlexAlign.START,
            children: new IElement[] { file }
        );

        var header = new Border(
            topBar,
            style: NKBorderStyle.GetBorderless(),
            padding: new Spacing(0, 1),
            sizing: new Sizing(Dimension.GrowTrack(), Dimension.Chars(1))
        );

        using var canvas  = new NKCharCanvas(40, 10);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        header.Render(context, new Size2D(40, 10));

        // Let's check canvas content
        var canvasStr = new System.Text.StringBuilder();

        for (var y = 0; y < 10; y++) {
            for (var x = 0; x < 40; x++)
                canvasStr.Append(canvas.Data[x, y].Char);

            canvasStr.AppendLine();
        }

        // Check if menu rendered
        var rendered = canvasStr.ToString();
        Assert.Contains("New", rendered);
    }

    [Fact]
    public void Button_InsideColoredContainer_InheritsContainerBackground() {
        var button = Button.FromText("ClickMe");

        var container = new Border(
            button,
            style: NKBorderStyle.GetBorderless(),
            background: NKColor.Magenta
        );

        using var canvas  = new NKCharCanvas(20, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        container.Render(context, new Size2D(20, 5));

        // Container filled with Magenta
        // Button text "ClickMe" is rendered inside with border and padding
        // Every cell rendered by button (including text, padding, border) should have BColor = Magenta, not Default!
        for (var y = 0; y < 3; y++)
        for (var x = 0; x < 10; x++) {
            var cell = canvas.Data[x, y];

            if (cell.Char != ' ' || cell.Style.BColor != NKColor.Default)
                Assert.Equal(NKColor.Magenta, cell.Style.BColor);
        }
    }

    [Fact]
    public void DropdownButton_InsideColoredContainer_InheritsContainerBackground() {
        var dropdownBtn = new DropdownButton("Select");

        var container = new Border(
            dropdownBtn,
            style: NKBorderStyle.GetBorderless(),
            background: NKColor.Magenta
        );

        using var canvas  = new NKCharCanvas(20, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        container.Render(context, new Size2D(20, 5));

        // Find cells where 'S', 'e', 'l', 'e', 'c', 't', and '▼' are drawn
        for (var x = 0; x < 15; x++) {
            var cell = canvas.Data[x, 1];

            if (cell.Char is 'S' or 'e' or 'l' or 'c' or 't' or '▼')
                Assert.Equal(NKColor.Magenta, cell.Style.BColor);
        }
    }

    [Fact]
    public void Button_InFileMenu_RetainsBlackBackground() {
        var fileMenu = new Border(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                children: new IElement[] {
                    new Button(
                        new Text(new AnsiString("New              Ctrl+N")),
                        borderStyle: NKBorderStyle.Borderless
                    )
                }
            ),
            style: NKBorderStyle.GetNormal(NKStyle.Default with { BColor = NKColor.Black }),
            background: NKColor.Black
        );

        using var canvas  = new NKCharCanvas(30, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        fileMenu.Render(context, new Size2D(30, 5));

        // Border corners and lines should have BColor = Black
        Assert.Equal(NKColor.Black, canvas.Data[0, 0].Style.BColor);

        // Text "New" should have BColor = Black
        // 'N' at [2, 1] due to border (1) + button padding (1)
        Assert.Equal('N',           canvas.Data[2, 1].Char);
        Assert.Equal(NKColor.Black, canvas.Data[2, 1].Style.BColor);
    }

    [Fact]
    public void DropdownButton_Implements_IHighlightableElement() {
        var btn = new DropdownButton("Test");
        Assert.IsAssignableFrom<IHighlightableElement>(btn);
        Assert.False(btn.IsHighlighted);

        btn.SetHighlighted(true);
        Assert.True(btn.IsHighlighted);

        btn.SetHighlighted(false);
        Assert.False(btn.IsHighlighted);

        btn.Focus();
        Assert.True(btn.IsHighlighted);

        btn.Blur();
        Assert.False(btn.IsHighlighted);
    }

    [Fact]
    public void Button_And_DropdownButton_MouseEnter_RegistersInHitMap() {
        var btnEntered   = false;
        var ddBtnEntered = false;

        var btn = new Button(new Text(new AnsiString("Action")), onMouseEnter: _ => btnEntered = true);

        var ddBtn = new DropdownButton("Options") {
            OnMouseEnter = (Action<ElementMouseEventArgs>)(_ => ddBtnEntered = true)
        };

        using var canvas  = new NKCharCanvas(50, 5);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);

        btn.Render(context, new Size2D(20, 2));

        using (context.PushOffset(new Point2D(25, 0))) {
            ddBtn.Render(context, new Size2D(20, 2));
        }

        var dispatcher = new ElementsMouseDispatcher();
        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(5, 1), false, true));

        Assert.True(btnEntered);

        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(30, 1), false, true));
        Assert.True(ddBtnEntered);
    }

    [Fact]
    public void SelectionGroup_Initializes_HighlightedIndex_And_Highlights_Item() {
        var btn1 = new Button(new Text(new AnsiString("One")));
        var btn2 = new Button(new Text(new AnsiString("Two")));

        var group = new SelectionGroup(
            new Flex(new IElement[] { btn1, btn2 }) { Direction = FlexDirection.COLUMN },
            [btn1, btn2]
        ) {
            HighlightedIndex = 1
        };

        Assert.False(btn1.IsHighlighted);
        Assert.True(btn2.IsHighlighted);
    }

    [Fact]
    public void DropdownButton_HandleKey_TriggersOnClickWithIsKeyboardTrue() {
        ElementMouseEventArgs? receivedArgs = null;

        var btn = new DropdownButton("File") {
            OnClick = (Action<ElementMouseEventArgs>)(args => receivedArgs = args)
        };

        btn.Focus();
        var enterKey = new KeyEventArgs(KeyCode.ENTER, KeyModifiers.NONE, '\r', true);
        var handled  = btn.HandleKey(enterKey);

        Assert.True(handled);
        Assert.NotNull(receivedArgs);
        Assert.True(receivedArgs.IsKeyboard);
    }

    [Fact]
    public void TopNavSubmenu_SelectionGroup_KeyboardTraversal_And_HighlightRendering() {
        var normalStyle = new NKStyle(NKColor.White, NKColor.Black);
        var hoverStyle  = new NKStyle(NKColor.White, NKColor.FromRgb(30, 90, 160));

        var mnemonicStyle = NKStyle.Inherit with {
            Styles = NKTextStyles.UNDERLINE,
            InheritedStyles = ~NKTextStyles.UNDERLINE
        };

        var ansi1 = new AnsiString("New",  [new AnsiString.StyleMarker(0, mnemonicStyle), new AnsiString.StyleMarker(1, NKStyle.Inherit)]);
        var ansi2 = new AnsiString("Open", [new AnsiString.StyleMarker(0, mnemonicStyle), new AnsiString.StyleMarker(1, NKStyle.Inherit)]);

        var btn1 = new Button(
            new Text(ansi1),
            normalStyle: normalStyle,
            hoverStyle: hoverStyle,
            focusStyle: hoverStyle,
            borderStyle: NKBorderStyle.Borderless
        );

        var btn2 = new Button(
            new Text(ansi2),
            normalStyle: normalStyle,
            hoverStyle: hoverStyle,
            focusStyle: hoverStyle,
            borderStyle: NKBorderStyle.Borderless
        );

        var items = new IElement[] { btn1, btn2 };

        var group = new SelectionGroup(
            new Flex(
                direction: FlexDirection.COLUMN,
                gap: 0,
                alignItems: FlexAlign.STRETCH,
                children: items
            ),
            items
        ) {
            Orientation      = SelectionOrientation.VERTICAL,
            WrapNavigation   = true,
            HighlightedIndex = 0
        };

        var menu = new Border(
            group,
            style: NKBorderStyle.GetNormal(NKStyle.Default with { BColor = NKColor.Black }),
            background: NKColor.Black
        );

        // btn1 should be highlighted, btn2 not
        Assert.True(btn1.IsHighlighted);
        Assert.False(btn2.IsHighlighted);

        using var canvas  = new NKCharCanvas(20, 6);
        var       hitMap  = new HitMap();
        var       context = new RenderContext(canvas, hitMap);
        menu.Render(context, new Size2D(20, 6));

        // Check that btn1 has hoverStyle background (30, 90, 160)
        // Inside border: y=1 is btn1 row, x=1..18
        var highlightBlue = NKColor.FromRgb(30, 90, 160);
        Assert.Equal(highlightBlue,          canvas.Data[2, 1].Style.BColor);
        Assert.Equal(NKTextStyles.UNDERLINE, canvas.Data[2, 1].Style.Styles & NKTextStyles.UNDERLINE);

        // Now move highlight down (e.g. via MoveHighlight or HighlightedIndex = 1)
        group.MoveHighlight(FocusDirection.NEXT);
        Assert.False(btn1.IsHighlighted);
        Assert.True(btn2.IsHighlighted);

        using var canvas2  = new NKCharCanvas(20, 6);
        var       hitMap2  = new HitMap();
        var       context2 = new RenderContext(canvas2, hitMap2);
        menu.Render(context2, new Size2D(20, 6));

        // btn1 row (y=1) is now normal (Black), btn2 row (y=2) is highlight blue
        Assert.Equal(NKColor.Black,          canvas2.Data[2, 1].Style.BColor);
        Assert.Equal(highlightBlue,          canvas2.Data[2, 2].Style.BColor);
        Assert.Equal(NKTextStyles.UNDERLINE, canvas2.Data[2, 2].Style.Styles & NKTextStyles.UNDERLINE);
    }

    [Fact]
    public void DropdownButton_BorderlessWithPadding_AlignsArrowAtRightEdgeAndFillsHover() {
        var hoverBg = NKColor.FromRgb(45, 45, 50);

        var button = new DropdownButton("All") {
            BorderStyle = NKBorderStyle.Borderless,
            Padding     = new Spacing(0, 1),
            HoverStyle  = new NKStyle(NKColor.White, hoverBg)
        };

        var size = button.Measure(new LayoutContext(new Size2D(40, 5), new Size2D(40, 5)));

        // 1 left pad + 3 ("All") + 1 gap + 1 ('▼') + 1 right pad = 7
        Assert.Equal(7, size.X);

        using var canvas = new NKCharCanvas(12, 3);
        var       hitMap = new HitMap();
        hitMap.Clear();
        button.Render(new RenderContext(canvas, hitMap), size);
        hitMap.Commit();

        Assert.Equal(' ', canvas.Data[0, 0].Char);
        Assert.Equal('A', canvas.Data[1, 0].Char);
        Assert.Equal('l', canvas.Data[2, 0].Char);
        Assert.Equal('l', canvas.Data[3, 0].Char);
        Assert.Equal(' ', canvas.Data[4, 0].Char);
        Assert.Equal('▼', canvas.Data[5, 0].Char);

        var dispatcher   = new ElementsMouseDispatcher();
        var visualEvents = 0;
        dispatcher.VisualStateChanged += () => visualEvents++;

        dispatcher.Dispatch(hitMap, new MouseEventArgs(MouseButton.RELEASE, KeyModifiers.NONE, new Point2D(2, 0), false, true));
        Assert.Equal(1, visualEvents);
        Assert.True(button.IsHovered.AsT);

        canvas.Clean();
        button.Render(new RenderContext(canvas, hitMap), size);
        Assert.Equal(hoverBg, canvas.Data[4, 0].Style.BColor);
    }
}