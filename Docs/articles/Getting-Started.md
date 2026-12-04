# Getting Started with NeoKolors

This guide helps you choose the right NeoKolors NuGet packages, configure your .NET project, and choose a learning path for what you want to build.

---

## 1. Prerequisites

- **.NET SDK**: .NET 8.0, .NET 10.0, or .NET 11.0 (preview). Core libraries also target `.NET Standard 2.1` where applicable.
- **Terminal Encoding**: Ensure UTF-8 output so box-drawing borders, Braille spinners, and fractional block progress bars render cleanly:
  ```csharp
  Console.OutputEncoding = System.Text.Encoding.UTF8;
  ```
- **TrueColor Terminal**: Any modern VT-compliant terminal (Windows Terminal, WezTerm, Ghostty, iTerm2, Kitty, Alacritty, GNOME Terminal, VS Code integrated terminal) supports 24-bit RGB (`NKColor`), SGR 1006 mouse events, and alternate buffers.

---

## 2. Package Selection Guide

Choose only the packages your project needs:

| Use Case | Packages to Install |
| :--- | :--- |
| **Colored strings, palettes & Sixel** | `NeoKolors.Common` |
| **Terminal I/O, input events, logging, crash formatting** | `NeoKolors.Console` (includes `Common` & `Extensions`) |
| **String/grid/case-conversion helpers** | `NeoKolors.Extensions` |
| **Type-safe config trees & XML/XSD settings** | `NeoKolors.Settings` |
| **Inline spinners, progress bars & live status** | `NeoKolors.Tui.Widgets` |
| **Full-screen interactive TUI application** | `NeoKolors.Tui` + `NeoKolors.Tui.Lifecycle.Apps` |
| **2D terminal game engine** | `NeoKolors.Tui.Core` + `NeoKolors.Tui.Lifecycle.Game2D` |
| **Custom ASCII/FIGlet terminal banners** | `NeoKolors.Tui.Fonts` + `NeoKolors.Tui.Fonts.Assets` |
| **Font creation & compilation CLI** | `dotnet tool install -g NeoKolors.Tools.NKFont` |

---

## 3. Creating Your First Project

```bash
dotnet new console -n MyNeoKolorsApp
cd MyNeoKolorsApp

# Example: Console diagnostics + inline widgets
dotnet add package NeoKolors.Console
dotnet add package NeoKolors.Tui.Widgets
```

In `Program.cs`:

```csharp
using System.Text;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Widgets;

Console.OutputEncoding = Encoding.UTF8;

NKConsole.WriteLine("NeoKolors initialized!", NKColor.FromRgb(0, 220, 180));

await NKWidgets.StatusAsync("Checking environment...", async ctx => {
    await Task.Delay(500);
    ctx.Success("Ready!");
});
```

---

## 4. Native I/O Drivers (`NK_ENABLE_NATIVE_IO`)

`NeoKolors.Console` automatically selects the best terminal driver for the host operating system when native I/O is enabled, and falls back to managed `System.Console` otherwise:

- **Linux**: Native POSIX `termios` raw mode, `poll()` asynchronous event loop, and `SIGWINCH` resize detection.
- **Windows**: Native Win32 Console API (`ReadConsoleInputW`, VT output processing).
- **Fallback**: `DotnetInputDriver` / `DotnetOutputDriver` using `System.Console`.

You can explicitly switch to the managed fallback at runtime via `NKConsole.UseDotnetDrivers()` or restore platform defaults with `NKConsole.ResetIoDrivers()`.

---

## 5. Next Steps

Follow the structured tutorials based on what you are building:

- **Foundation**: [Colors, Styles & AnsiStrings](tutorials/01-Colors-Styles-and-AnsiStrings.md) · [Console I/O, Logging & Exceptions](tutorials/02-Console-Input-Logging-and-Exceptions.md) · [Extensions](tutorials/03-Extensions-and-Text-Utilities.md) · [Settings](tutorials/04-Settings-and-Configuration.md)
- **TUI Applications**: [TUI Quick-Start](../../Src/Tui/Docs/Tutorial-Quickstart.md) · [Layouts, Styling & Custom Elements](tutorials/05-Tui-Layouts-Styling-and-Custom-Elements.md) · [Forms, Focus & Popups](tutorials/06-Tui-Forms-Focus-and-Popups.md)
- **Inline CLI & Games**: [Inline Widgets & Live Console](tutorials/07-Inline-Widgets-and-Live-Console.md) · [2D Terminal Games](tutorials/08-Game2D-Development.md)
- **Typography**: [Custom Fonts Tutorial](../../Src/Tui/Docs/Fonts/Tutorial-Custom-Fonts.md) · [nkfont CLI Workflow](tutorials/09-NKFont-CLI-Workflow.md)
