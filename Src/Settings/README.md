# NeoKolors.Settings

[![Build & Test](https://img.shields.io/github/actions/workflow/status/KryKomDev/NeoKolors/ci.yml?branch=main&style=for-the-badge&label=Build%20%26%20Test&labelColor=%232a313c)](https://github.com/KryKomDev/NeoKolors/actions/workflows/ci.yml) [![NuGet Version](https://img.shields.io/nuget/v/NeoKolors.Settings?style=for-the-badge&labelColor=%232a313c&color=%23e051c6)](https://www.nuget.org/packages/NeoKolors.Settings) [![NuGet Downloads](https://img.shields.io/nuget/dt/NeoKolors.Settings?style=for-the-badge&labelColor=%232a313c&color=%23d69a00)](https://www.nuget.org/packages/NeoKolors.Settings) [![License](https://img.shields.io/github/license/KryKomDev/NeoKolors?style=for-the-badge&labelColor=%232a313c&color=%2358a6ff)](https://github.com/KryKomDev/NeoKolors/blob/main/LICENSE)

`NeoKolors.Settings` is a type-safe configuration building and parsing system for defining validated
argument trees, mutually exclusive method groups, XML/XSD schemas, and strongly-typed result
constructors.

---

## Usage

Let's say you have a class or record `C(int Value)` where `Value` must be between `-10` and `10`:

```csharp
using NeoKolors.Settings;
using NeoKolors.Settings.Builder;

public record C(int Value);

var builder = new SettingsBuilder<C>((in ISettingsNodeCollection<C> nodes) =>
    nodes.Node("default", node =>
        node.Argument("field", Arguments.Integer(min: -10, max: 10, defaultValue: 0))
            .Constructs((in Context context) => new C(context.GetInt("field")))
    )
);

Context ctx = builder.Parse();
ctx.Set("field", 5);

C result = builder.Execute(ctx);
```

---

## Core Concepts

### `SettingsNode<TResult>`

A `SettingsNode<TResult>` organizes named `IArgument` entries, `SettingsMethodGroup`s, and a
`.Constructs(...)` delegate that transforms a parsed `Context` into `TResult`.

### `Arguments` & `IArgument`

The static `Arguments` factory class provides strongly typed, validated argument definitions:

- `Bool()` → `BoolArgument`
- `Integer()`, `UInteger()`, `Long()`, `ULong()`, `Float()`, `Double()`
- `String(...)` → `StringArgument` (plus `WordArgument` directly in `NeoKolors.Settings.Argument`)
- `Path(...)` → `PathArgument` (`AllowedPathType`: `FILE`, `DIRECTORY`, `NOT_EXISTING`)
- `SingleSelect(...)`, `SingleSelectEnum<T>()` → `SingleSelectArgument<T>`
- `MultiSelect(...)`, `MultiSelectEnum<T>()` → `MultiSelectArgument<T>`
- `SelectionList(...)`, `SelectionListEnum<T>()` → `SelectionListArgument<T>`

### `SettingsMethodGroup` & `SettingsMethodOption`

Use `SettingsMethodGroup` when users can choose between alternative configuration paths (e.g.,
PIN vs. password authentication):

```csharp
using NeoKolors.Settings;
using NeoKolors.Settings.Builder;

public record Auth(string Name, string Passcode);

var builder = new SettingsBuilder<Auth>((in ISettingsNodeCollection<Auth> nodes) =>
    nodes.Node("default", node =>
        node.Argument("name", Arguments.String(defaultValue: "guest"))
            .Group("auth", g => g
                .Argument("passcode", Arguments.String())
                .Option("pin", opt => opt
                    .Argument("pin", Arguments.Integer(0, 9999, 1234))
                    .OnMerge((in Context target, Context optCtx) => {
                        target.Set("passcode", optCtx.GetInt("pin").ToString());
                    }))
                .Option("password", opt => opt
                    .Argument("password", Arguments.String(defaultValue: "secret"))
                    .OnMerge((in Context target, Context optCtx) => {
                        target.Set("passcode", optCtx.GetString("password"));
                    })))
            .Constructs((in Context ctx) => new Auth(
                ctx.GetString("name"),
                ctx.GetString("passcode")
            ))
    )
);
```

Options can also call `.AutoMerges()` to copy all of their arguments directly into the parent
context.

### XML & XSD Support

- **`XsdSettingsBuilder`**: Generates an XML Schema (`.xsd`) from an `ISettingsBuilder` or
  `ISettingsNode`.
- **`XmlSettingsReader<TResult>`**: Populates a `SettingsNode<TResult>` from an XML file
  (`ReadXmlFile(string path)`).

> [!NOTE]
> The `NeoKolors.Settings.Command` namespace defines `CommandDispatcher<TResult>`,
`CommandNode<TResult>`, and `CommandSyntax` abstractions; runtime command parsing/execution on
`CommandDispatcher` and `CommandNode` is currently unimplemented (`NotImplementedException`).
