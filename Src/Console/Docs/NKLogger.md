# Logging and Diagnostics Engine

**[NKLogger](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Console/Logger/NKLogger.cs)**
provides high-performance, asynchronous structured logging capabilities for the NeoKolors ecosystem.
It supports multiple logging levels, ANSI-colored output formatting, file targets, and custom layout
configurations.

---

## 1. Log Levels & Methods

`NKLogger` exposes methods corresponding to different diagnostic priority levels:

```csharp
public void Crit(string message);  // Critical system failure
public void Error(string message); // Operational errors
public void Warn(string message);  // Warning conditions
public void Info(string message);  // Informational notifications
public void Debug(string message); // Debugging traces
public void Trace(string message); // Low-level detailed tracing
```

### Overloads

- **Object inputs**: Logs the `ToString()` value of any object. E.g., `logger.Debug(myObject);`
- **Structured / Composite Formatting**: E.g.,
  `logger.Info("Initial startup complete in {Elapsed}ms", elapsedMs);`

---

## 2. Global Diagnostics Access (`NKDebug`)

The static class
**[NKDebug](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Console/NKDebug.cs)** acts
as the central hub for logging. It provides a default static logger (`NKDebug.Logger`) and holds
configuration switches:

```csharp
using NeoKolors.Console;

// Log info using the global logger
NKDebug.Info("Application initialized successfully.");

// Configure global exception interception
NKDebug.ExceptionFormatting = true;
NKDebug.EnableExceptionInterruption();
```

---

## 3. Logger Configurations & Writers

Each logger instance routes messages through its `Writer` (`ILogWriter`: `AnsiLogWriter`,
`TextLogWriter`, `BinaryLogWriter`, or `CompositeLogWriter`) and filters by `NKLogLevel`:

```csharp
// Configure logger level filters
NKDebug.Logger.Level = NKLogLevel.CRITICAL | NKLogLevel.ERROR | NKLogLevel.WARNING | NKLogLevel.INFORMATION;

// Or use helper switches
NKDebug.SetLogErrors();
NKDebug.SetFileLogging(LogFileConfig.Replace("./app.log"));

// Switch to plain uncolored text output
NKDebug.UseSimpleMessages();
```

For more on writer configurations, log rotation, and DI integration, see
**[Logging & Diagnostics](Logging.md)**, **[LoggerConfig](LoggerConfig.md)**, and
**[LogFileConfig](LogFileConfig.md)**.
