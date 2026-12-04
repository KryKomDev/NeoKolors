# NeoKolors Console Drivers

The `NeoKolors.Console.Driver` namespace contains the low-level input and output terminal drivers
responsible for communicating directly with virtual terminal emulators and platform-specific console
APIs.

---

## Architecture Overview

Terminal drivers are split cleanly into three responsibilities:

1. **`IInputDriver`**: Captures raw terminal inputs (keystrokes, mouse events, window focus changes,
   terminal resize notifications, bracketed paste, VT query responses) and decodes them into
   strongly-typed event objects.
2. **`IOutputDriver`**: Writes formatted characters, spans, and strings (including ANSI escape
   sequences) to the terminal output stream.
3. **`IAnsiRequestDriver`**: Coordinates pending Virtual Terminal query requests (`AddRequest()`).

```mermaid
classDiagram
    class IInputDriver {
        <<interface>>
        +event KeyEventHandler Key
        +event MouseEventHandler Mouse
        +event ResizeEventHandler Resize
        +event PasteEventHandler Paste
        +event FocusInEventHandler FocusIn
        +event FocusOutEventHandler FocusOut
        +event VTQueryResponseHandler VTQuery
        +Start()
        +Stop()
        +RequestVTQuery(VTQuery request)
        +GetSize() Size2D
    }

    class IOutputDriver {
        <<interface>>
        +Write(ReadOnlySpan~char~ value)
        +Write(string value)
        +WriteLine(string value)
    }

    class IAnsiRequestDriver {
        <<interface>>
        +AddRequest()
    }

    class LinuxInputDriver {
    }
    class LinuxOutputDriver {
    }
    class WindowsInputDriver {
    }
    class WindowsOutputDriver {
    }
    class DotnetInputDriver {
    }
    class DotnetOutputDriver {
    }

    IInputDriver <|.. LinuxInputDriver
    IInputDriver <|.. WindowsInputDriver
    IInputDriver <|.. DotnetInputDriver

    IOutputDriver <|.. LinuxOutputDriver
    IOutputDriver <|.. WindowsOutputDriver
    IOutputDriver <|.. DotnetOutputDriver
```

---

## Driver Implementations

### 1. Native Linux Driver (`LinuxInputDriver` & `LinuxOutputDriver`)

Designed specifically for POSIX/Linux systems (enabled when `NK_ENABLE_NATIVE_IO` is defined):

- **Direct P/Invoke / Syscalls**: Uses direct native calls to `termios` (`tcgetattr`, `tcsetattr`),
  `ioctl` (`TIOCGWINSZ`), and POSIX `poll()` with a self-pipe wakeup mechanism.
- **Raw Terminal Mode**: Bypasses the standard .NET runtime input buffering, enabling raw input mode
  with canonical processing and echo disabled.
- **Asynchronous Non-Blocking Input Loop**: Worker thread blocks efficiently on `STDIN_FILENO` and
  the control pipe via `poll()`, consuming 0% CPU when idle while waking immediately on
  stop/signals.
- **SGR Mouse Protocol**: Parses SGR 1006 extended mouse tracking sequences (`\x1b[<...M` and
  `\x1b[<...m`), accurately decomposing button presses, modifier keys, coordinates, and scroll wheel
  ticks.
- **Terminal Resize Handling**: Intercepts `SIGWINCH` signals to notify the application instantly
  when the terminal window dimensions change.

---

### 2. Native Windows Driver (`WindowsInputDriver` & `WindowsOutputDriver`)

Designed specifically for Windows environments (Windows Terminal, ConHost, PowerShell):

- **Win32 Console API**: Directly interfaces with `kernel32.dll` via `GetStdHandle`,
  `GetConsoleMode`, `SetConsoleMode`, and `ReadConsoleInputW`.
- **Virtual Terminal Processing**: Enables `ENABLE_VIRTUAL_TERMINAL_PROCESSING` (0x0004) and
  `ENABLE_VIRTUAL_TERMINAL_INPUT` (0x0200) for native ANSI sequence support.
- **Low-Level Event Interception**: Decodes raw `INPUT_RECORD` structures containing
  `KEY_EVENT_RECORD`, `MOUSE_EVENT_RECORD`, `WINDOW_BUFFER_SIZE_RECORD`, and `FOCUS_EVENT_RECORD`.

---

### 3. Managed .NET Fallback Driver (`DotnetInputDriver` & `DotnetOutputDriver`)

A pure managed C# driver providing cross-platform fallback compatibility:

- Uses `System.Console.ReadKey(true)` and parses incoming ANSI escape sequences using
  `DotnetAnsiParser`.
- Writes directly to standard console streams (`System.Console.Out`).

---

## Automatic Platform Selection

When using `NKConsole`, the optimal driver pair is selected automatically:

```csharp
using NeoKolors.Console;

// NKConsole detects the current operating system:
// - On Linux: Instantiates LinuxInputDriver & LinuxOutputDriver
// - On Windows: Instantiates WindowsInputDriver & WindowsOutputDriver
// - Fallback: Instantiates DotnetInputDriver & DotnetOutputDriver

// Enter Alternate Screen Buffer and hide cursor:
NKConsole.EnableAltBuffer();
NKConsole.HideCursor();

// Subscribe to unified mouse reporting:
NKConsole.Mouse += mouseEvent => {
    NKConsole.WriteLine($"Mouse action at {mouseEvent.Position}: button={mouseEvent.Button}, pressed={mouseEvent.IsPress}");
};

// Listen to keypresses:
NKConsole.Key += keyInfo => {
    if (keyInfo.Down) {
        NKConsole.WriteLine($"Key pressed: {keyInfo.Key}");
    }
};
```
