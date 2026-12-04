# NeoKolors TUI Elements Type Hierarchy

`NeoKolors.Tui.Elements` uses a lightweight composition-oriented interface hierarchy rather than
deep inheritance chains. Every visual node implements `IElement`, while containers, focusable
controls, selectable groups, and animated controls opt into specialized capability interfaces.

---

## 1. Capability Interfaces

```mermaid
classDiagram
    class IElement {
        <<interface>>
        +Render(RenderContext context, Size2D parent)
        +Measure(LayoutContext context) Size2D
    }

    class IElementContainer {
        <<interface>>
        +GetChildren() IEnumerable~IElement~
    }

    class IFocusableElement {
        <<interface>>
        +bool HasFocus
        +bool IsFocusable
        +int TabIndex
        +bool CanReceiveFocus
        +Focus()
        +Blur()
        +HandleKey(KeyEventArgs args) bool
    }

    class IHighlightableElement {
        <<interface>>
        +bool IsHighlighted
        +SetHighlighted(bool highlighted)
    }

    class ISelectableElement {
        <<interface>>
        +bool IsSelected
        +SetSelected(bool selected)
    }

    class IFocusGroup {
        <<interface>>
        +int HighlightedIndex
    }

    class ITickableElement {
        <<interface>>
        +Tick(TimeSpan delta)
    }

    IElement <|-- IElementContainer
    IElement <|-- IFocusableElement
    IFocusableElement <|-- IFocusGroup
    IElement <|-- IHighlightableElement
    IElement <|-- ISelectableElement
    IElement <|-- ITickableElement
```

---

## 2. Element Categories

### Layout & Presentation (`IElement`, `IElementContainer`)

- **`Flex` / `FlexBox` / `FlexItem`**: Linear flexbox layout along `ROW` or `COLUMN` axes.
- **`Grid` / `GridCell`**: Explicit row/column track grid with spanning.
- **`Border`**: Single-child frame with `IBorderStyle`, `Padding`, `Margin`, and `Background`.
- **`ScrollViewer`**: Clipped scrollable viewport for tall/wide child trees.
- **`Table`**: Header + 2D cell grid styled with `ITableStyle`.
- **`List` / `ListItem`**: Generated marker lists via `ListPointGenerator`.
- **`Text`**: Plain, `AnsiString`, reactive `Func<AnsiString>`, or `IAsciiFont` typography.
- **`MouseRegion`**: Hit-test wrapper exposing mouse callbacks on any element.

### Interactive & Focusable Controls (`IFocusableElement`, `IFocusGroup`)

- **`Button`**: Clickable/enter-activatable action trigger (`IHighlightableElement`).
- **`TextInput`**: Editable text/password line (`ITickableElement` for cursor blink).
- **`NumberInput` / `NumberPicker`**: Numeric stepper and direct input (`ITickableElement`).
- **`Slider`**: Range slider along horizontal or vertical axes.
- **`SelectionList<T>` / `SelectionList`**: Single-select radio or multi-select checkbox list.
- **`SelectionGroup` & `SelectableItem`**: Arbitrary element group with arrow/tab navigation
  (`IFocusGroup`, `ISelectableElement`).
- **`Dropdown` & `DropdownButton`**: Trigger button + floating menu overlay.

### Overlays & Live Feedback

- **`Popup`**: Conditional overlay layer (`ZLayers.MODAL`) with `PopupBackdropEffect` (`DIM`,
  `DITHER`, `SOLID`, `NONE`).
- **`PopupWindow`**: Window chrome with title bar, optional close button, drop shadow, and `Alert`/
  `Confirm`/`Prompt` factories.
- **`SpinnerElement`**, **`ProgressBarElement`**, **`StatusElement`**: Animated progress/status
  indicators (`ITickableElement`).

---

## 3. Focus Traversal & Hit Testing

1. **Tree Discovery (`FocusTreeWalker`)**: Walks `IElementContainer.GetChildren()` to discover
   focusable controls ordered by `TabIndex` and tree position.
2. **Scoped Focus (`FocusScope` & `ElementsKeyboardDispatcher`)**: Supports modal focus trapping
   (`TrapFocus = true`), cycle/contained/passthrough boundary modes (`FocusNavigationMode`), and
   automatic focus restoration on scope exit.
3. **Mouse-to-Focus Sync**: Assigning `mouseDispatcher.KeyboardDispatcher = keyboardDispatcher`
   automatically focuses clicked `IFocusableElement` controls during mouse dispatch.
