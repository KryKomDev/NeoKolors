// NeoKolors
// Copyright (c) 2026 KryKom

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Specifies how stepper/spin buttons are arranged for a numeric input.
/// </summary>
public enum NumberSpinMode {
    /// <summary>No stepper buttons. Up/down arrow keys and mouse wheel still adjust the value.</summary>
    NONE,

    /// <summary>Buttons are placed on opposite sides: [ - ]  value  [ + ].</summary>
    SPLIT,

    /// <summary>Buttons are placed compactly on the right side: [ value ▲▼ ].</summary>
    INLINE
}