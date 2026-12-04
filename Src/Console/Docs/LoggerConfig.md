# Logger Configuration

`NeoKolors.Console` configures formatting and filtering cleanly across `NKLogger` (`NKLogLevel`) and
its `ILogWriter` implementations:

- **`AnsiLogWriter`** configured via **`AnsiLoggerConfig`** (inherits `TextLoggerConfig`)
- **`TextLogWriter`** configured via **`TextLoggerConfig`**
- **`LogIndentationConfig`** for nested `BeginScope(...)` indentation

*(The legacy `LoggerConfig` struct is kept for backward compatibility; prefer `AnsiLoggerConfig` and
`TextLoggerConfig` for new code.)*

---

## 1. Filter Levels (`NKLogLevel`)

```csharp
public NKLogLevel Level { get; set; }
```

Determines which log messages are written. By default, it is a flags mask:
`CRITICAL | ERROR | WARNING | INFORMATION | DEBUG | TRACE` (`NKLogLevel.ALL`). You can filter logs
directly on `NKLogger` or via helper methods:

```csharp
// Only print error and critical logs
myLogger.Level = NKLogLevel.ERROR | NKLogLevel.CRITICAL;
```

---

## 2. Style and Colors (`AnsiLoggerConfig`)

`AnsiLoggerConfig` lets you customize `NKStyle` themes for each severity level (`CriticalStyle`,
`ErrorStyle`, `WarningStyle`, `InfoStyle`, `DebugStyle`, `TraceStyle`), toggle colors (`UseColors`),
and control inline exception formatting (`FormatExceptions`, `ExceptionFormat`):

```csharp
var writer = new AnsiLogWriter(Console.Out, new AnsiLoggerConfig {
    UseColors        = true,
    ShowTime         = true,
    TimeFormat       = "HH:mm:ss.fff",
    ShowSource       = true,
    FormatExceptions = true
});
```

---

## 3. Formatting Flags (`TextLoggerConfig`)

* **`ShowTime`** (`bool`): Displays timestamps using `TimeFormat` (default `"HH:mm:ss"`).
* **`ShowSource`** (`bool`): Includes the logger `Source` label.
* **`Indentation`** (`LogIndentationConfig`): Controls scope indentation prefix/width.

---

## 4. File & Binary Targets

Use `TextLogWriter.CreateFromFile(...)` / `LogFileConfig` for plain text files, `BinaryLogWriter`
for compact `.blog` records (`NKLogRecordSerializer`), or `CompositeLogWriter` to broadcast to
multiple writers simultaneously. See **[LogFileConfig](LogFileConfig.md)** and
**[Logging & Diagnostics](Logging.md)**.
