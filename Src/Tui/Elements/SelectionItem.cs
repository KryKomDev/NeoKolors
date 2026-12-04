// NeoKolors
// Copyright (c) 2026 KryKom

using NeoKolors.Common;
using NeoKolors.Tui.Core;

namespace NeoKolors.Tui.Elements;

/// <summary>
///     Represents an individual selectable item in a <see cref="SelectionList{T}" /> or
///     <see cref="ItemSelection{T}" />.
/// </summary>
/// <typeparam name="T">The type of the underlying item value.</typeparam>
public class SelectionItem<T> {

    /// <summary>
    ///     Gets the underlying value associated with this item.
    /// </summary>
    public T Value { get; init; }

    /// <summary>
    ///     Gets the visual text label displayed for this item.
    /// </summary>
    public AnsiString Label { get; init; }

    /// <summary>
    ///     Gets an optional custom UI element rendered as the content of this selection item.
    ///     When specified, this element is rendered in place of the default <see cref="Label" />
    ///     and <see cref="Description" />.
    /// </summary>
    public IElement? Content { get; init; }

    /// <summary>
    ///     Gets an optional secondary description or subtitle rendered alongside the item.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or sets whether this item is selectable and interactive.
    ///     Disabled items are rendered using disabled styling and are skipped during keyboard
    ///     navigation.
    ///     Default is <c>true</c>.
    /// </summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>
    ///     Gets an optional style override specifically for this item's text.
    /// </summary>
    public NKStyle? CustomStyle { get; init; }

    /// <summary>
    ///     Instance-unique hit target token ensuring isolated mouse hover and click tracking.
    /// </summary>
    internal readonly object HitTargetToken = new();

    /// <summary>
    ///     Reactive signal tracking whether the mouse pointer is currently hovering over this
    ///     item.
    /// </summary>
    public Signal<bool> IsHovered { get; } = new(false);

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionItem{T}" /> class.
    /// </summary>
    public SelectionItem(
        T          value,
        AnsiString label,
        string?    description = null,
        bool       isEnabled   = true,
        NKStyle?   customStyle = null
    ) {
        Value       = value;
        Label       = label;
        Description = description;
        IsEnabled   = isEnabled;
        CustomStyle = customStyle;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionItem{T}" /> class with a custom
    ///     UI element content.
    /// </summary>
    public SelectionItem(
        T        value,
        IElement content,
        bool     isEnabled   = true,
        NKStyle? customStyle = null
    ) {
        Value       = value;
        Content     = content;
        Label       = new AnsiString(value?.ToString() ?? string.Empty);
        IsEnabled   = isEnabled;
        CustomStyle = customStyle;
    }

    /// <summary>
    ///     Initializes a new instance of the <see cref="SelectionItem{T}" /> class with a plain
    ///     text label.
    /// </summary>
    public SelectionItem(
        T        value,
        string   label,
        string?  description = null,
        bool     isEnabled   = true,
        NKStyle? customStyle = null
    ) : this(value, new AnsiString(label), description, isEnabled, customStyle) { }

    /// <summary>
    ///     Implicitly wraps a raw value into a <see cref="SelectionItem{T}" />.
    ///     If the value is an <see cref="IElement" />, it is also assigned as
    ///     <see cref="Content" />.
    /// </summary>
    public static implicit operator SelectionItem<T>(T value) {
        if (value is IElement element)
            return new SelectionItem<T>(value, element);

        return new SelectionItem<T>(value, value?.ToString() ?? string.Empty);
    }
}

/// <summary>
///     Factory and convenience helpers for creating <see cref="SelectionItem{T}" /> instances.
/// </summary>
public static class SelectionItem {

    /// <summary>
    ///     Creates a new <see cref="SelectionItem{T}" /> instance.
    /// </summary>
    public static SelectionItem<T> Create<T>(
        T        value,
        string   label,
        string?  description = null,
        bool     isEnabled   = true,
        NKStyle? customStyle = null
    ) =>
        new(value, label, description, isEnabled, customStyle);

    /// <summary>
    ///     Creates a new <see cref="SelectionItem{T}" /> instance with an ANSI formatted label.
    /// </summary>
    public static SelectionItem<T> Create<T>(
        T          value,
        AnsiString label,
        string?    description = null,
        bool       isEnabled   = true,
        NKStyle?   customStyle = null
    ) =>
        new(value, label, description, isEnabled, customStyle);

    /// <summary>
    ///     Creates a new <see cref="SelectionItem{T}" /> instance hosting a custom UI element.
    /// </summary>
    public static SelectionItem<T> Create<T>(
        T        value,
        IElement content,
        bool     isEnabled   = true,
        NKStyle? customStyle = null
    ) =>
        new(value, content, isEnabled, customStyle);

    /// <summary>
    ///     Creates a new <see cref="SelectionItem{IElement}" /> instance from a UI element.
    /// </summary>
    public static SelectionItem<IElement> Create(
        IElement content,
        bool     isEnabled   = true,
        NKStyle? customStyle = null
    ) =>
        new(content, content, isEnabled, customStyle);
}