//
// NeoKolors
// Copyright (c) 2026 KryKom
//

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static NeoKolors.Console.WinImports;

namespace NeoKolors.Console;

/// <summary>
///     Represents a utility class for interacting with Windows console input handles.
///     Performs operations related to retrieving and managing standard input handles in a
///     Windows environment.
/// </summary>
internal class WindowsInput : IDisposable {

    private static readonly NKLogger LOGGER = NKDebug.GetLogger<WindowsInput>();

    private readonly WinVtInModes     _originalModes;
    private readonly nint             _handle;
    private          bool             _disposed   = false;
    private          WinInputRecord[] _readBuffer = [];

    public bool IsEnabled  { get; private set; }
    public bool IsDisabled => !IsEnabled;

    public WinVtInModes Modes => GetModes();

    private const WinVtInModes ENABLED_MODES = 0
        | WinVtInModes.ENABLE_MOUSE_INPUT
        | WinVtInModes.ENABLE_EXTENDED_FLAGS;

    private const WinVtInModes DISABLED_MODES = 0
        | WinVtInModes.ENABLE_QUICK_EDIT_MODE
        | WinVtInModes.ENABLE_PROCESSED_INPUT
        | WinVtInModes.ENABLE_LINE_INPUT
        | WinVtInModes.ENABLE_ECHO_INPUT
        | WinVtInModes.ENABLE_VIRTUAL_TERMINAL_INPUT;

    public WindowsInput() {
        _handle = GetStdIn();

        // handle some cases of the handle
        switch (_handle) {
            case -1: {
                Win32Exception.Throw(GetLastError());
            }

                return;
            case 0: {
                LOGGER.Crit("No associated stdin handle available.");
            }

                return;
        }

        // store the original VT modes to be restored on this instance disposal
        if (!GetStdInMode(_handle, out _originalModes))
            Win32Exception.ThrowLast();
    }

    /// <summary>
    ///     Updates the standard input mode of the console to the specified configuration.
    /// </summary>
    /// <param name="modes">
    ///     A set of flags representing the desired console input modes. The modes define specific
    ///     behaviors
    ///     for handling input, such as enabling virtual terminal input or mouse input.
    /// </param>
    /// <exception cref="Win32Exception">
    ///     Thrown when the operation to set the console's input mode fails.
    /// </exception>
    internal void SetModes(WinVtInModes modes) {
        if (!SetStdInMode(_handle, modes))
            Win32Exception.ThrowLast();
    }

    /// <summary>
    ///     Retrieves the current input mode of the console's standard input handle.
    /// </summary>
    /// <param name="mode">
    ///     An output parameter that, on successful completion, contains a set of flags
    ///     representing the current console input modes. These flags define specific
    ///     behaviors for handling input, such as processing line input or enabling mouse input.
    /// </param>
    /// <exception cref="Win32Exception">
    ///     Thrown when the operation to retrieve the current input mode fails.
    /// </exception>
    public void GetModes(out WinVtInModes mode) {
        if (!GetStdInMode(_handle, out mode))
            Win32Exception.ThrowLast();
    }

    /// <summary>
    ///     Retrieves the current input mode of the console's standard input handle.
    /// </summary>
    /// <returns>
    ///     A set of flags representing the current console input modes. These flags define
    ///     specific
    ///     behaviors for handling input, such as processing line input or enabling mouse input.
    /// </returns>
    /// <exception cref="Win32Exception">
    ///     Thrown when the operation to retrieve the current input mode fails.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WinVtInModes GetModes() {
        GetModes(out var mode);

        return mode;
    }

    /// <summary>
    ///     Determines whether there are pending input events in the standard input buffer.
    /// </summary>
    /// <returns>
    ///     A boolean value indicating whether input events are available in the console's input
    ///     buffer.
    ///     Returns true if there are one or more input events available for processing; otherwise,
    ///     false.
    /// </returns>
    public unsafe bool HasInput() {
        WinInputRecord dummy;

        if (!PeekConsoleInput(_handle, (nint)(&dummy), 1, out var eventsRead))
            LOGGER.Error($"Failed to peek stdin buffer. Exit code: {GetLastError()}");

        return eventsRead > 0;
    }

    /// <summary>
    ///     Retrieves the number of unread input events currently available in the console input
    ///     buffer.
    /// </summary>
    /// <returns>
    ///     The count of unread input events in the console input buffer as an unsigned 32-bit
    ///     integer.
    /// </returns>
    /// <exception cref="Win32Exception">
    ///     Thrown when there is a failure in retrieving the count of input events from the
    ///     console.
    /// </exception>
    public uint GetUnreadCount() {
        GetNumberOfConsoleInputEvents(_handle, out var count);

        return count;
    }

    /// <summary>
    ///     Reads a single input event from the standard input buffer of the Windows console.
    /// </summary>
    /// <returns>
    ///     A collection of <see cref="WinImports.WinInputRecord" /> representing the input events
    ///     read from the standard input buffer.
    ///     If no input events are available, returns an empty collection.
    /// </returns>
    public WinInputRecord? ReadInput() {
        const int read = 1;
        var       buff = Marshal.AllocHGlobal(Marshal.SizeOf<WinInputRecord>() * read);

        try {
            if (!ReadConsoleInput(_handle, buff, read, out var eventsRead))
                LOGGER.Error($"Failed to read stdin buffer. Exit code: {GetLastError()}");

            return eventsRead == 0
                ? default
                : Marshal.PtrToStructure<WinInputRecord>(buff);
        }
        finally {
            Marshal.FreeHGlobal(buff);
        }
    }

    /// <summary>
    ///     Attempts to retrieve input events from the console's input buffer.
    /// </summary>
    /// <param name="input">
    ///     When this method returns, contains the input event records
    ///     retrieved from the console's input buffer, if available; otherwise, an empty
    ///     collection.
    /// </param>
    /// <returns>
    ///     A boolean value indicating whether input events were successfully retrieved.
    ///     Returns true if one or more input events are available and retrieved; otherwise, false.
    /// </returns>
    public bool TryGetInputs(out Span<WinInputRecord> input) {
        if (!GetNumberOfConsoleInputEvents(_handle, out var pendingCount) || pendingCount == 0) {
            input = [];

            return false;
        }

        var read = checked((int)pendingCount);

        if (_readBuffer.Length < read)
            _readBuffer = new WinInputRecord[Math.Max(read, 64)];

        uint eventsRead;

        fixed (WinInputRecord* ptr = _readBuffer) {
            if (!ReadConsoleInput(_handle, (nint)ptr, pendingCount, out eventsRead))
                LOGGER.Error($"Failed to read stdin buffer. Exit code: {GetLastError()}");
        }

        if (eventsRead > 0) {
            input = _readBuffer.AsSpan(0, (int)eventsRead);

            return true;
        }

        input = [];

        return false;
    }

    /// <summary>
    ///     Attempts to retrieve a single input event from the console input buffer.
    /// </summary>
    /// <param name="input">
    ///     When this method returns, contains the retrieved input event record if successful;
    ///     otherwise, null.
    /// </param>
    /// <returns>
    ///     True if an input event was successfully retrieved; otherwise, false.
    /// </returns>
    public bool TryGetInput([NotNullWhen(true)] out WinInputRecord? input) {
        const int read = 1;
        var       buff = Marshal.AllocHGlobal(Marshal.SizeOf<WinInputRecord>() * read);

        try {
            if (!ReadConsoleInput(_handle, buff, read, out var eventsRead))
                LOGGER.Error("Failed to read stdin buffer. Exit code: {GetLastError}", GetLastError());

            if (eventsRead > 0) {
                input = Marshal.PtrToStructure<WinInputRecord>(buff);

                return true;
            }

            input = null;

            return false;
        }
        finally {
            Marshal.FreeHGlobal(buff);
        }
    }

    /// <summary>
    ///     Enables enhanced input modes for the console.
    ///     Updates the console's standard input handle to use the specified
    ///     configurations, including enabling mouse input and extended input flags,
    ///     while disabling quick edit mode and processed input mode.
    /// </summary>
    /// <exception cref="Win32Exception">
    ///     Thrown when the operation to enable the console input modes fails.
    /// </exception>
    public void Enable() {
        if (IsEnabled)
            return;

        // configure VT the modes
        var modes = (_originalModes | ENABLED_MODES) & ~DISABLED_MODES;

        // set the VT modes
        if (!SetStdInMode(_handle, modes))
            Win32Exception.ThrowLast();

        IsEnabled = true;
    }

    /// <summary>
    ///     Disables the enhanced input modes for the console by restoring the original input
    ///     configuration.
    ///     This operation resets any modifications made to the console input modes during the
    ///     lifecycle
    ///     of the current <see cref="WindowsInput" /> instance.
    /// </summary>
    /// <exception cref="Win32Exception">
    ///     Thrown when the operation to reset the console's input modes fails.
    /// </exception>
    public void Disable() {
        if (IsDisabled)
            return;

        // reset the VT modes
        if (!SetStdInMode(_handle, _originalModes))
            Win32Exception.ThrowLast();

        IsEnabled = false;
    }

    public void Dispose() {
        if (_disposed)
            return;

        _disposed = true;
        IsEnabled = false;

        if (!FlushConsoleInputBuffer(_handle))
            throw new Win32Exception(
                $"Failed to flush stdin buffer. Exit code: {GetLastError()}, {Marshal.GetLastWin32Error()}"
            );

        SetStdInMode(_handle, _originalModes);
    }
}