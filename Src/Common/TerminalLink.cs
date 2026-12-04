// NeoKolors
// Copyright (c) 2026 KryKom

using System.Diagnostics;

namespace NeoKolors.Common;

/// <summary>
///     Provides utilities for formatting terminal OSC 8 hyperlinks and opening URLs in the
///     system browser.
/// </summary>
public static class TerminalLink {

    /// <summary>
    ///     Formats a label wrapped in OSC 8 hyperlink escape sequences pointing to the specified
    ///     URL.
    /// </summary>
    /// <param name="url">The target hyperlink URL.</param>
    /// <param name="label">The visible text label.</param>
    /// <param name="id">Optional OSC 8 link identifier for grouping adjacent or wrapped cells.</param>
    /// <returns>A formatted string containing OSC 8 start/end escape sequences.</returns>
    public static string Format(string url, string label, string? id = null) {
        if (string.IsNullOrEmpty(url))
            return label;

        return string.IsNullOrEmpty(id)
            ? EscapeCodes.GetLink(url, label)
            : EscapeCodes.GetLink(url, label, id);
    }

    /// <summary>
    ///     Attempts to open the specified URL in the default system application/browser.
    /// </summary>
    /// <param name="url">
    ///     The absolute URL to open (supports http, https, mailto, and file
    ///     schemes).
    /// </param>
    /// <returns><c>true</c> if the URL launch was initiated; otherwise, <c>false</c>.</returns>
    public static bool OpenUrl(string? url) {
        if (string.IsNullOrWhiteSpace(url))
            return false;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            return false;

        if (uri.Scheme is not ("http" or "https" or "mailto" or "file"))
            return false;

        try {
            if (OperatingSystem.IsWindows()) {
                Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });

                return true;
            }

            if (OperatingSystem.IsLinux()) {
                var psi = new ProcessStartInfo("xdg-open") { UseShellExecute = false };
                psi.ArgumentList.Add(uri.AbsoluteUri);
                Process.Start(psi);

                return true;
            }

            if (OperatingSystem.IsMacOS()) {
                var psi = new ProcessStartInfo("open") { UseShellExecute = false };
                psi.ArgumentList.Add(uri.AbsoluteUri);
                Process.Start(psi);

                return true;
            }

            return false;
        }
        catch {
            return false;
        }
    }
}