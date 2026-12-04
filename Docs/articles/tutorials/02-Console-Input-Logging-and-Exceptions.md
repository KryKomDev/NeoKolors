# Tutorial: Console Input, Logging & Exception Formatting (`NeoKolors.Console`)

In this tutorial, you will learn how to use `NKConsole` for styled output, alternate buffers, and asynchronous keyboard/mouse input interception, configure `NKLogger`/`NKDebug` across console, text, and binary (`.blog`) targets, and customize `ExceptionFormatter` for readable crash diagnostics.

---

## 1. Prerequisites

```bash
dotnet new console -n ConsoleTutorial
cd ConsoleTutorial
dotnet add package NeoKolors.Console
```

---

## 2. Styled Terminal Output & Screen Control

`NKConsole` provides styled write helpers (`Write`, `WriteLine`, `WriteF`, `WriteB`, `WriteBF`) alongside cursor and alternate screen buffer controls:

```csharp
using System.Text;
using NeoKolors.Common;
using NeoKolors.Console;

Console.OutputEncoding = Encoding.UTF8;

NKConsole.WriteLine("Connected to server", NKColor.Green);
NKConsole.WriteLine("Warning: high latency", new NKStyle(NKColor.Yellow, NKColor.Inherit, NKTextStyles.BOLD));

// Format string overloads (WriteF / WriteLineF)
NKConsole.WriteLineF("Processed {0} items in {1} ms", NKColor.Cyan, 128, 14.2);

// Move cursor and query window size
var size = NKConsole.WindowSize;
NKConsole.WriteLine($"Terminal size: {size.X}x{size.Y}");
```

---

## 3. Asynchronous Keyboard, Mouse & Resize Interception

For interactive CLI tools and TUIs, enable input interception on `NKConsole`. Always restore terminal state inside a `finally` block so the user's shell is never left in raw mode or with a hidden cursor.

```csharp
using NeoKolors.Common;
using NeoKolors.Console;

var cts = new CancellationTokenSource();

NKConsole.Key += k => {
    if (!k.Down) return;

    NKConsole.WriteLine($"Key: {k.Key} Char: '{k.Char}' Modifiers: {k.Modifiers}", NKColor.Cyan);

    if (k.Key == KeyCode.ESCAPE || k.Char is 'q' or 'Q')
        cts.Cancel();
};

NKConsole.Mouse += m => {
    if (m.IsPress) {
        NKConsole.WriteLine($"Mouse {m.Button} pressed at ({m.Position.X}, {m.Position.Y})", NKColor.Magenta);
    }
};

try {
    NKConsole.HideCursor();
    NKConsole.EnableAltBuffer();

    // Configure SGR mouse reporting (NONE, DOWN, RELEASE, DRAG, MOVE, ALL)
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.ALL;
    NKConsole.StartInputInterception();

    NKConsole.WriteLine("Press keys or click anywhere. Press Q or Esc to exit.");

    while (!cts.IsCancellationRequested) {
        Thread.Sleep(25);
    }
}
finally {
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.NONE;
    NKConsole.StopInputInterception();
    NKConsole.DisableAltBuffer();
    NKConsole.ShowCursor();
}
```

### Querying Terminal Capabilities (VT Queries)

You can also query terminal pixel dimensions or alternate buffer state asynchronously:

```csharp
var cellPx = await NKConsole.GetCellSizePxAsync();
var altOn  = await NKConsole.GetAltBufStateAsync();
```

---

## 4. Structured Logging with `NKDebug` and `NKLogger`

`NKDebug` provides a global logger ready to use out of the box, while `NKLogger` lets you build scoped loggers and compose multiple `ILogWriter` backends.

### Writing to Console, Text Files, and Binary Logs (`.blog`)

```csharp
using NeoKolors.Console;

// Quick global configuration
NKDebug.SetLogAll();
NKDebug.SetFileLogging(LogFileConfig.NewDatetime("./logs/app.log"));

NKDebug.Info("Application booted");
NKDebug.Warn("Cache miss for user profile");
NKDebug.Error("Database connection timed out");

// Or configure a custom multi-writer pipeline (binary .blog + plain text file)
using var binaryStream = new FileStream("./logs/session.blog", FileMode.Create, FileAccess.Write);

var logger = new NKLogger(
    writer: new CompositeLogWriter(
        new BinaryLogWriter(binaryStream),
        TextLogWriter.CreateFromFile("./logs/session.log", append: false),
        new AnsiLogWriter(Console.Out)
    ),
    level: NKLogLevel.ALL,
    source: "AuthService"
);

logger.Debug("Validating JWT signature");
logger.Crit("Unrecoverable token key mismatch");
```

### Reading Back Binary `.blog` Records

```csharp
using var readStream = File.OpenRead("./logs/session.blog");
while (NKLogRecordSerializer.TryDeserialize(readStream, out var record)) {
    Console.WriteLine($"[{record.Time:HH:mm:ss}] [{record.Level}] {record.Message}");
}
```

### Integrating with `Microsoft.Extensions.Logging`

```csharp
using Microsoft.Extensions.Logging;
using NeoKolors.Console;

using var factory = LoggerFactory.Create(builder => {
    builder.AddNeoKolors(opts => {
        opts.Level = NKLogLevel.INFO | NKLogLevel.WARN | NKLogLevel.ERROR | NKLogLevel.CRIT;
    });
    builder.AddNeoKolorsFile("./logs/host.log");
});

var log = factory.CreateLogger("Worker");
log.LogInformation("Worker started at {Time}", DateTimeOffset.UtcNow);
```

---

## 5. Pretty Exception Formatting (`ExceptionFormatter`)

`ExceptionFormatter` renders clean, syntax-highlighted stack traces with configurable borders, path formatting, and preset themes (`Default`, `Compact`, `Detailed`, `Minimal`, `Plain`):

```csharp
using NeoKolors.Console;

// Customize appearance
ExceptionFormatter.Config = ExceptionFormat.Detailed with {
    BorderStyle = ExceptionBorderStyle.BOX,
    PathFormat  = PathFormatMode.FILE_NAME_ONLY
};

try {
    RunRiskyOperation();
}
catch (Exception ex) {
    ExceptionFormatter.Print(ex);
}

static void RunRiskyOperation() =>
    throw new InvalidOperationException("Configuration key 'ApiToken' is missing.");
```

You can also automatically redirect `AppDomain.CurrentDomain.UnhandledException` to the formatter or log file via `NKDebug.ExceptionFormatting = true;` and `NKDebug.RedirectFatalToLog = true;`.

---

## Next Steps

- [Console Architecture & Drivers](../../../Src/Console/Docs/Console-Overview.md)
- [Logging & Diagnostics](../../../Src/Console/Docs/Logging.md)
- [Exception Formatting](../../../Src/Console/Docs/Exception-Formatter.md)
- [Tutorial 3: Extensions & Text Utilities](03-Extensions-and-Text-Utilities.md)
