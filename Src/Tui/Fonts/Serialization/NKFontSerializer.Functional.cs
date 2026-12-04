// NeoKolors
// Copyright (c) KryKom 2026

using System.Reflection;
using System.Text;
using System.Xml;
using NeoKolors.Console;

namespace NeoKolors.Tui.Fonts;

public class NKFontDeserializationResult {
    public NKFont?               Font     { get; }
    public IReadOnlyList<string> Errors   { get; }
    public IReadOnlyList<string> Warnings { get; }
    public IReadOnlyList<string> Infos    { get; }

    public bool Success => Font != null && Errors.Count == 0;

    public NKFontDeserializationResult(NKFont? font, IReadOnlyList<string> errors, IReadOnlyList<string> warnings, IReadOnlyList<string> infos) {
        Font     = font;
        Errors   = errors;
        Warnings = warnings;
        Infos    = infos;
    }

    /// <summary>
    ///     Formats all recorded errors (and optionally warnings) into a concise human-readable
    ///     report.
    /// </summary>
    public string FormatErrorSummary(bool includeWarnings = false, int maxErrors = 10) {
        var sb = new StringBuilder();

        if (Errors.Count > 0) {
            var count = Math.Min(Errors.Count, maxErrors);

            for (var i = 0; i < count; i++) {
                if (i > 0)
                    sb.AppendLine();

                sb.Append(Errors.Count > 1 ? $"- {Errors[i]}" : Errors[i]);
            }

            if (Errors.Count > maxErrors)
                sb.AppendLine().Append($"... and {Errors.Count - maxErrors} more error(s).");
        }
        else if (Font == null) {
            sb.Append("Font compilation failed with no specific error details.");
        }

        if (includeWarnings && Warnings.Count > 0) {
            if (sb.Length > 0)
                sb.AppendLine();

            sb.Append($"Warnings ({Warnings.Count}):");

            foreach (var warning in Warnings)
                sb.AppendLine().Append($"! {warning}");
        }

        return sb.ToString();
    }
}

internal class DeserializationContext {
    private static readonly AsyncLocal<DeserializationContext?> CURRENT_CONTEXT = new();

    public static DeserializationContext? Current => CURRENT_CONTEXT.Value;

    public static IDisposable Enter(DeserializationContext context) {
        var previous = CURRENT_CONTEXT.Value;
        CURRENT_CONTEXT.Value = context;

        return new DisposableAction(() => CURRENT_CONTEXT.Value = previous);
    }

    /// <summary>
    ///     Pushes an active XML reader location onto the current deserialization context so
    ///     attribute parsers can automatically annotate diagnostics with file, line, and column.
    /// </summary>
    public static IDisposable PushXmlReader(string sourceName, IXmlLineInfo? lineInfo) {
        var current = CURRENT_CONTEXT.Value;

        if (current == null)
            return NoopDisposable.INSTANCE;

        current._locationStack.Push(new LocationScope(sourceName, lineInfo));

        return new DisposableAction(
            () => {
                if (current._locationStack.Count > 0)
                    current._locationStack.Pop();
            }
        );
    }

    /// <summary>
    ///     Pushes a named compilation location scope onto the current deserialization context.
    /// </summary>
    public static IDisposable PushLocation(string location) {
        var current = CURRENT_CONTEXT.Value;

        if (current == null)
            return NoopDisposable.INSTANCE;

        current._locationStack.Push(new LocationScope(location, null));

        return new DisposableAction(
            () => {
                if (current._locationStack.Count > 0)
                    current._locationStack.Pop();
            }
        );
    }

    private readonly Stack<LocationScope> _locationStack = new();

    public List<string> Errors   { get; } = [];
    public List<string> Warnings { get; } = [];
    public List<string> Infos    { get; } = [];

    internal string FormatMessage(string message) {
        if (_locationStack.Count == 0)
            return message;

        var top    = _locationStack.Peek();
        var prefix = top.FormatPrefix();

        if (string.IsNullOrEmpty(prefix) || message.StartsWith(prefix, StringComparison.Ordinal))
            return message;

        return prefix + message;
    }

    private readonly record struct LocationScope(string Source, IXmlLineInfo? LineInfo) {
        public string FormatPrefix() {
            if (LineInfo is { LineNumber: > 0 })
                return $"{Source}({LineInfo.LineNumber},{LineInfo.LinePosition}): ";

            return string.IsNullOrEmpty(Source) ? string.Empty : $"{Source}: ";
        }
    }

    private sealed class NoopDisposable : IDisposable {
        public static readonly NoopDisposable INSTANCE = new();
        public                 void           Dispose() { }
    }

    private class DisposableAction : IDisposable {
        private readonly Action _action;

        public DisposableAction(Action action) {
            _action = action;
        }

        public void Dispose() => _action();
    }
}

internal class FontSerializerLogger {
    private readonly NKLogger _logger = NKDebug.GetLogger("NKFontSerializer");

    public void Error(string message) {
        if (DeserializationContext.Current is { } ctx)
            ctx.Errors.Add(ctx.FormatMessage(message));
        else
            _logger.Error(message);
    }

    public void Error(string format, params object[] args) => Error(string.Format(format, args));

    public void Warn(string message) {
        if (DeserializationContext.Current is { } ctx)
            ctx.Warnings.Add(ctx.FormatMessage(message));
        else
            _logger.Warn(message);
    }

    public void Warn(string format, params object[] args) => Warn(string.Format(format, args));

    public void Info(string message) {
        if (DeserializationContext.Current is { } ctx)
            ctx.Infos.Add(message);
        else
            _logger.Info(message);
    }

    public void Info(string format, params object[] args) => Info(string.Format(format, args));

    public void Crit(string message) {
        if (DeserializationContext.Current is { } ctx)
            ctx.Errors.Add("CRITICAL: " + ctx.FormatMessage(message));
        else
            _logger.Crit(message);
    }

    public void Crit(string format, params object[] args) => Crit(string.Format(format, args));
}

public static partial class NKFontSerializer {
    private static void RecordDeserializationException(DeserializationContext context, Exception ex) {
        var unwrapped = UnwrapException(ex);

        if (unwrapped is FontSerializerException fse) {
            if (!context.Errors.Any(e => e.Contains(fse.Message, StringComparison.Ordinal)))
                context.Errors.Add(context.FormatMessage(fse.Message));

            return;
        }

        var detail = FormatExceptionChain(unwrapped);

        if (!context.Errors.Any(e => e.Contains(detail, StringComparison.Ordinal)))
            context.Errors.Add(context.FormatMessage($"Failed during font compilation: {detail}"));
    }

    private static Exception UnwrapException(Exception ex) {
        var current = ex;

        while (true) {
            if (current is AggregateException agg && agg.InnerExceptions.Count == 1 && agg.InnerException != null) {
                current = agg.InnerException;

                continue;
            }

            if (current is TargetInvocationException tie && tie.InnerException != null) {
                current = tie.InnerException;

                continue;
            }

            break;
        }

        return current;
    }

    private static string FormatExceptionChain(Exception ex) {
        if (ex is XmlException xmlEx)
            return $"Invalid XML at line {xmlEx.LineNumber}, column {xmlEx.LinePosition}: {xmlEx.Message}";

        if (ex is InvalidOperationException ioe && ioe.InnerException != null) {
            if (ioe.InnerException is XmlException innerXml)
                return $"Invalid XML at line {innerXml.LineNumber}, column {innerXml.LinePosition}: {innerXml.Message}";

            return $"{ioe.Message} {ioe.InnerException.Message}";
        }

        return ex.InnerException != null ? $"{ex.Message} ({ex.InnerException.Message})" : ex.Message;
    }

    private static NKFontDeserializationResult ExecuteTryDeserialize(Func<NKFont?> action) {
        var context = new DeserializationContext();

        using (DeserializationContext.Enter(context)) {
            NKFont? font = null;

            try {
                font = action();
            }
            catch (Exception ex) {
                RecordDeserializationException(context, ex);
            }

            return new NKFontDeserializationResult(font, context.Errors, context.Warnings, context.Infos);
        }
    }

    private static async Task<NKFontDeserializationResult> ExecuteTryDeserializeAsync(Func<Task<NKFont?>> action) {
        var context = new DeserializationContext();

        using (DeserializationContext.Enter(context)) {
            NKFont? font = null;

            try {
                font = await action();
            }
            catch (Exception ex) {
                RecordDeserializationException(context, ex);
            }

            return new NKFontDeserializationResult(font, context.Errors, context.Warnings, context.Infos);
        }
    }

    /// <summary>
    ///     Functional XML font deserializer that avoids direct side-effects during execution and
    ///     returns all collected diagnostic logs as values.
    /// </summary>
    public static NKFontDeserializationResult TryDeserializeXml(string path) => ExecuteTryDeserialize(() => DeserializeXml(path));

    /// <summary>
    ///     Functional XML font deserializer that avoids direct side-effects during execution and
    ///     returns all collected diagnostic logs as values.
    /// </summary>
    public static Task<NKFontDeserializationResult> TryDeserializeXmlAsync(string path) => ExecuteTryDeserializeAsync(() => DeserializeXmlAsync(path));

    /// <summary>
    ///     Functional XML font archive deserializer that avoids direct side-effects during
    ///     execution and returns all collected diagnostic logs as values.
    /// </summary>
    public static NKFontDeserializationResult TryDeserializeXmlArchive(Stream archive) => ExecuteTryDeserialize(() => DeserializeXmlArchive(archive));

    /// <summary>
    ///     Functional XML font archive deserializer that avoids direct side-effects during
    ///     execution and returns all collected diagnostic logs as values.
    /// </summary>
    public static Task<NKFontDeserializationResult> TryDeserializeXmlArchiveAsync(Stream archive) => ExecuteTryDeserializeAsync(() => DeserializeXmlArchiveAsync(archive));
}