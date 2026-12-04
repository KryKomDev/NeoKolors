# Tutorial: TUI Forms, Keyboard Focus & Popups

In this tutorial, you will learn how to build interactive forms using `TextInput`, `NumberInput`, `Slider`, `SelectionList<T>`, `SelectionGroup`, and `Dropdown`, route keyboard navigation with `ElementsKeyboardDispatcher` and `FocusScope`, and display modal dialogs with `Popup` and `PopupWindow`.

---

## 1. Text, Number & Slider Inputs

### `TextInput` (Plain & Password Fields)

```csharp
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;

var username = new Signal<string>("");

var nameInput = new TextInput(
    initialText: "",
    placeholder: "Enter username...",
    onTextChanged: text => username.Value = text,
    onSubmit: text => Console.Title = $"Hello {text}"
);

var passwordInput = new TextInput(placeholder: "Password...") {
    IsPassword = true,
    MaskChar = '•'
};
```

### `NumberInput`, `NumberPicker` & `Slider`

```csharp
var portInput = new NumberPicker(
    value: 8080,
    min: 1,
    max: 65535,
    step: 1,
    onValueChanged: val => { /* handle port change */ }
);

var volumeSlider = new Slider(
    value: 50,
    min: 0,
    max: 100,
    step: 5,
    trackLength: 20
);
```

---

## 2. Selection Controls (`SelectionList`, `SelectionGroup`, `Dropdown`)

### Radio & Checkbox Lists (`SelectionList`)

```csharp
var roleSelect = SelectionList.Radio("Admin", "Editor", "Viewer");
roleSelect.OnSelectionChanged = role => { /* single selection */ };

var featuresSelect = SelectionList.Checkbox("Logging", "Telemetry", "Metrics");
featuresSelect.OnMultipleSelectionChanged = selected => { /* multi selection */ };
```

### Composable Focus Groups (`SelectionGroup` & `SelectableItem`)

When you want custom elements inside a keyboard-navigable group, use `SelectionGroup` with `SelectableItem`:

```csharp
var item1 = new SelectableItem(new Text("Option Alpha"));
var item2 = new SelectableItem(new Text("Option Beta"));

var group = new SelectionGroup(item1, item2) {
    SelectionMode = SelectionMode.SINGLE,
    NavigationKeys = GroupNavigationKeys.ARROWS_AND_TAB
};

group.Submitted += (index, element) => { /* user pressed Enter */ };
```

### `Dropdown` & `DropdownButton`

```csharp
var menuOpen = new Signal<bool>(false);
var trigger  = new DropdownButton("Choose Region...", menuOpen);
var options  = SelectionList.Radio("us-east-1", "eu-central-1", "ap-northeast-1");

options.OnSelectionChanged = region => {
    trigger.Label.Value = region ?? "Choose Region...";
    menuOpen.Value = false;
};

var regionDropdown = new Dropdown(trigger, new Border(options), isOpen: menuOpen);
```

---

## 3. Keyboard Focus Routing (`ElementsKeyboardDispatcher` & `FocusScope`)

`ElementsKeyboardDispatcher` walks your `IElement` tree (`RootElement`) to manage `Tab` / `Shift+Tab`, directional arrow navigation, and key forwarding to the currently focused `IFocusableElement` (such as `TextInput`, `Button`, `SelectionList`).

```csharp
var keyboard = new ElementsKeyboardDispatcher {
    RootElement = rootTree,
    EnableTabNavigation = true
};

// Connect mouse clicks to automatically update keyboard focus
var mouse = new ElementsMouseDispatcher {
    KeyboardDispatcher = keyboard
};

// Focus the first focusable control on startup
keyboard.FocusFirst();

NKConsole.Key += k => {
    if (keyboard.Dispatch(k)) {
        view.Invalidate();
        loopStrategy.SignalWakeup();
    }
};
```

> [!TIP]
> Remember to tick `ITickableElement` controls (like `TextInput`'s blinking cursor or `SpinnerElement`) if your loop runs animations, or call `textInput.Tick(delta)` before rendering.

---

## 4. Modal Popups & Focus Trapping (`Popup`, `PopupWindow`, `FocusScope`)

`Popup` overlays an element over a child tree with optional background dimming (`PopupBackdropEffect.DIM` or `DITHER`), and `PopupWindow` provides ready-made `Alert`, `Confirm`, and `Prompt` dialogs.

```csharp
var showConfirm = new Signal<bool>(false);

var dialog = PopupWindow.Confirm(
    title: "Delete File?",
    message: "This action cannot be undone.",
    onConfirm: () => {
        /* perform delete */
        showConfirm.Value = false;
    },
    onCancel: () => showConfirm.Value = false
);

var pageWithModal = new Popup(
    child: mainPageLayout,
    popup: dialog,
    isOpen: showConfirm,
    placement: PopupPlacement.CENTER,
    isModal: true,
    backdropEffect: PopupBackdropEffect.DIM,
    dimFactor: 0.4f
);
```

### Trapping Tab Focus Inside a Modal

When a modal opens, push a `FocusScope` with `TrapFocus = true` so `Tab` stays inside the modal and restores previous focus when popped:

```csharp
var modalScope = new FocusScope(
    root: dialog,
    navigationMode: FocusNavigationMode.CYCLE,
    trapFocus: true,
    autoFocusFirst: true,
    restoreFocusOnExit: true
);

using (keyboard.PushScope(modalScope)) {
    // Focus stays trapped inside `dialog` until disposed
}
```

---

## Next Steps

- [Elements Suite](../../../Src/Tui/Elements/README.md)
- [Elements Hierarchy Spec](../../../Src/Tui/Docs/Elements/Type-Hierarchy.md)
- [Tutorial 8: Inline Widgets & Live Console UI](07-Inline-Widgets-and-Live-Console.md)
