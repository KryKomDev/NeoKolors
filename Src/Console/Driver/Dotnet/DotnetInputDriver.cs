// NeoKolors
// Copyright (c) 2025 KryKom

using Metriks;
using NeoKolors.Console.Ansi;
using static NeoKolors.Common.EscapeCodes;

namespace NeoKolors.Console;

/// <summary>
///     Represents the .NET input driver implementation for handling console input events.
/// </summary>
/// <remarks>
///     This class is responsible for managing and processing console input events such as
///     keyboard input,
///     mouse events, focus events, paste events, and terminal queries. It uses pure ANSI
///     parsing for decoding
///     and interpreting input sequences. This driver is designed to work in conjunction with
///     the NeoKolors
///     console framework.
/// </remarks>
public class DotnetInputDriver : IInputDriver<DotnetInputDriverConfig> {
    private static readonly NKLogger LOGGER = NKDebug.GetLogger("DotnetInputDriver");

    public event MouseEventHandler?      Mouse          = delegate { };
    public event KeyEventHandler?        Key            = delegate { };
    public event FocusInEventHandler?    FocusIn        = delegate { };
    public event FocusOutEventHandler?   FocusOut       = delegate { };
    public event ResizeEventHandler?     Resize         = delegate { };
    public event PasteEventHandler?      Paste          = delegate { };
    public event VTQueryResponseHandler? VTQuery        = delegate { };
    public event VTQueryTimeoutHandler?  VTQueryTimeout = delegate { };

    private readonly record struct QueuedVTRequest(VTQuery Query, int Attempts);

    private          bool                    _disposed = false;
    private          Thread?                 _inputThread;
    private          bool                    _isStopped = true;
    private readonly DotnetAnsiParser        _parser;
    private readonly LockObject              _queueLock    = new();
    private readonly Queue<QueuedVTRequest>  _requestQueue = new();
    private          DotnetInputDriverConfig _config;

    private ReportedMouseEvents _activeMouseLevel    = ReportedMouseEvents.NONE;
    private MouseReportProtocol _activeMouseProtocol = MouseReportProtocol.X10;

    private event Action OnStopped = delegate { };

    public bool IsRunning { get; private set; }

    public DotnetInputDriverConfig Config {
        get => _config;
        set {
            ArgumentNullException.ThrowIfNull(value);
            var old = _config;
            _config = value;
            ApplyConfigDiff(old, value);
        }
    }

    private void ApplyConfigDiff(DotnetInputDriverConfig? old, DotnetInputDriverConfig current) {
        if (old == null || old.MouseReportLevel != current.MouseReportLevel || old.MouseReportProtocol != current.MouseReportProtocol)
            ApplyMouseReporting();

        if (old == null || old.CtrlCForceQuits != current.CtrlCForceQuits)
            try {
                Stdio.TreatControlCAsInput = !current.CtrlCForceQuits;
            }
            catch (Exception ex) {
                LOGGER.Warn($"Failed to set TreatControlCAsInput: {ex.Message}");
            }
    }

    public DotnetInputDriver(DotnetInputDriverConfig? config = null) {
        _config = config ?? new DotnetInputDriverConfig();
        _parser = new DotnetAnsiParser(HandleUnused, _config.VTRequestTimeout);

        try {
            Stdio.TreatControlCAsInput = !_config.CtrlCForceQuits;
        }
        catch (Exception ex) {
            LOGGER.Warn($"Failed to set TreatControlCAsInput: {ex.Message}");
        }

        ApplyMouseReporting();
    }

    private void ApplyMouseReporting() {
        var targetLevel = _config.MouseReportLevel;

        var targetProtocol = targetLevel != ReportedMouseEvents.NONE
            ? _config.MouseReportProtocol
            : MouseReportProtocol.X10;

        if (_activeMouseLevel != targetLevel) {
            SetReportedMouseEvents(_activeMouseLevel, targetLevel);
            _activeMouseLevel = targetLevel;
        }

        if (_activeMouseProtocol != targetProtocol) {
            SetMouseReportProtocol(_activeMouseProtocol, targetProtocol);
            _activeMouseProtocol = targetProtocol;
        }
    }

    private void ResetMouseReporting() {
        if (_activeMouseLevel != ReportedMouseEvents.NONE) {
            SetReportedMouseEvents(_activeMouseLevel, ReportedMouseEvents.NONE);
            _activeMouseLevel = ReportedMouseEvents.NONE;
        }

        if (_activeMouseProtocol != MouseReportProtocol.X10) {
            SetMouseReportProtocol(_activeMouseProtocol, MouseReportProtocol.X10);
            _activeMouseProtocol = MouseReportProtocol.X10;
        }
    }

    private void HandleUnused(ConsoleKeyInfo[] keys) {
        if (!IsRunning)
            return;

        foreach (var k in keys)
            Key?.Invoke(new KeyEventArgs(k));
    }

    public void RequestVTQuery(VTQuery request) {
        lock (_queueLock) {
            _requestQueue.Enqueue(new QueuedVTRequest(request, 0));
        }
    }

    public bool CancelVTQuery(VTQuery request) {
        lock (_queueLock) {
            var list    = _requestQueue.ToList();
            var removed = list.RemoveAll(q => q.Query.Equals(request)) > 0;

            if (removed) {
                _requestQueue.Clear();

                foreach (var item in list)
                    _requestQueue.Enqueue(item);
            }

            return removed;
        }
    }

    public virtual void Start() {
        if (IsRunning)
            return;

        IsRunning = true;
        ApplyMouseReporting();

        _inputThread = new Thread(Intercept) {
            IsBackground = true,
            Priority     = ThreadPriority.BelowNormal,
            Name         = "NeoKolors .NET Input Interceptor"
        };

        _inputThread.Start();
    }

    public virtual void Stop() {
        IsRunning = false;
        ResetMouseReporting();
    }

    private void Intercept() {
        _isStopped = false;

        while (IsRunning) {
            // try to get some input
            try {
                if (Stdio.PeekU())
                    ProcessInput(_parser.Parse());
                else
                    Thread.Sleep(1);
            }
            catch (Exception e) when (e is InvalidOperationException or EndOfStreamException) {
                break;
            }
            catch (Exception e) {
                LOGGER.Error($"Input error: {e.Message}");
            }

            ProcessRequests();
        }

        _isStopped = true;
        OnStopped.Invoke();
    }

    private void ProcessInput(AnsiRecord? record) {
        if (record == null)
            return;

        var r = record.Value;

        switch (r.Type) {
            case AnsiRecordType.NONE:     break;
            case AnsiRecordType.KEY:      Key?.Invoke(r.Key); break;
            case AnsiRecordType.MOUSE:    Mouse?.Invoke(r.Mouse); break;
            case AnsiRecordType.PASTE:    Paste?.Invoke(r.Pasted); break;
            case AnsiRecordType.VT_QUERY: VTQuery?.Invoke(r.Query); break;
            case AnsiRecordType.FOCUS: {
                if (r.HasFocus)
                    FocusIn?.Invoke();
                else
                    FocusOut?.Invoke();
            }

                break;
            default: throw new ArgumentOutOfRangeException();
        }
    }

    private void ProcessRequests() {
        Queue<QueuedVTRequest>? currentRequests = null;

        // copy the queue
        lock (_queueLock) {
            if (_requestQueue.Count != 0) {
                currentRequests = new Queue<QueuedVTRequest>(_requestQueue);
                _requestQueue.Clear();
            }
        }

        // no requests
        if (currentRequests == null)
            return;

        var retried = new List<QueuedVTRequest>();

        // process individual requests
        foreach (var item in currentRequests) {
            NKConsole.Write(item.Query.GetEscSeq());

            var query        = item.Query;
            var parserResult = _parser.Parse(in query, out var response);

            LOGGER.Debug(parserResult);

            // determine if the request should be repeated
            if (parserResult == AnsiParser.ParserResult.SUCCESS) {
                VTQuery?.Invoke(response!.Value);
            }
            else if (item.Attempts < Config.VTRequestMaxRetries) {
                retried.Add(item with { Attempts = item.Attempts + 1 });
            }
            else {
                LOGGER.Warn($"VTQuery {item.Query.Type} failed with {parserResult} after {item.Attempts + 1} attempts.");
                VTQueryTimeout?.Invoke(item.Query, parserResult);
            }
        }

        if (retried.Count == 0)
            return;

        // Enqueue back retried requests
        lock (_queueLock) {
            foreach (var r in retried)
                _requestQueue.Enqueue(r);
        }
    }

    public Size2D GetSize() {
        try {
            return new Size2D(Stdio.BufferWidth, Stdio.BufferHeight);
        }
        catch (Exception) {
            return new Size2D(80, 25);
        }
    }

    public virtual void Dispose() {
        if (_disposed)
            return;

        LOGGER.Info("Stopping Dotnet input interceptor...");

        Stop();

        if (!_isStopped) {
            var are     = new AutoResetEvent(false);
            var handler = void () => are.Set();

            OnStopped += handler;
            are.WaitOne();
            OnStopped -= handler;
        }

        _disposed = true;
    }

    private static void WriteTerminal(string seq) {
        try {
            NKConsole.OutputDriver.Write(seq);
        }
        catch (Exception ex) {
            LOGGER.Warn($"Failed to write terminal escape sequence: {ex.Message}");
        }
    }

    private static void SetMouseReportProtocol(MouseReportProtocol newValue) {
        SetMouseReportProtocol(MouseReportProtocol.X10, newValue);
    }

    private static void SetMouseReportProtocol(MouseReportProtocol oldValue, MouseReportProtocol newValue) {
        var d = oldValue switch {
            MouseReportProtocol.X10        => null,
            MouseReportProtocol.UTF8       => MOUSE_EV_UTF8_OFF,
            MouseReportProtocol.SGR        => MOUSE_EV_SGR_OFF,
            MouseReportProtocol.SGR_PIXELS => MOUSE_EV_SGR_PIXELS_OFF,
            _                              => throw new ArgumentOutOfRangeException(nameof(oldValue), oldValue, null)
        };

        var e = newValue switch {
            MouseReportProtocol.X10        => null,
            MouseReportProtocol.UTF8       => MOUSE_EV_UTF8_ON,
            MouseReportProtocol.SGR        => MOUSE_EV_SGR_ON,
            MouseReportProtocol.SGR_PIXELS => MOUSE_EV_SGR_PIXELS_ON,
            _                              => throw new ArgumentOutOfRangeException(nameof(newValue), newValue, null)
        };

        // disable the original protocol
        if (d != null)
            WriteTerminal(d);

        // enable the new protocol
        if (e != null)
            WriteTerminal(e);

        LOGGER.Info($"Mouse reporting protocol set to {newValue}");
    }

    private static void SetReportedMouseEvents(ReportedMouseEvents newValue) {
        SetReportedMouseEvents(ReportedMouseEvents.NONE, newValue);
    }

    private static void SetReportedMouseEvents(ReportedMouseEvents oldValue, ReportedMouseEvents newValue) {
        var d = oldValue switch {
            ReportedMouseEvents.NONE       => null,
            <= ReportedMouseEvents.DOWN    => MOUSE_EV_ON_P_OFF,
            <= ReportedMouseEvents.RELEASE => MOUSE_EV_ON_PR_OFF,
            <= ReportedMouseEvents.DRAG    => MOUSE_EV_ON_PRD_OFF,
            <= ReportedMouseEvents.ALL     => MOUSE_EV_ON_ALL_OFF,
            _                              => throw new ArgumentOutOfRangeException(nameof(oldValue), oldValue, null)
        };

        var e = newValue switch {
            ReportedMouseEvents.NONE       => null,
            <= ReportedMouseEvents.DOWN    => MOUSE_EV_ON_P_ON,
            <= ReportedMouseEvents.RELEASE => MOUSE_EV_ON_PR_ON,
            <= ReportedMouseEvents.DRAG    => MOUSE_EV_ON_PRD_ON,
            <= ReportedMouseEvents.ALL     => MOUSE_EV_ON_ALL_ON,
            _                              => throw new ArgumentOutOfRangeException(nameof(newValue), newValue, null)
        };

        // disable the original level
        if (d != null)
            WriteTerminal(d);

        // enable the new level
        if (e != null)
            WriteTerminal(e);

        LOGGER.Info($"Mouse reporting level set to {newValue}.");
    }
}