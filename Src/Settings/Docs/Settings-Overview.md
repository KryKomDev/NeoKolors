# NeoKolors Settings Overview

`NeoKolors.Settings` is a typed configuration building and parsing system. It allows developers to
define hierarchical configuration schemas, validate inputs, model mutually exclusive option groups,
export XML Schemas (XSD), and construct strongly typed result objects.

---

## 1. Architectural Model

```mermaid
graph TD
    Builder["SettingsBuilder&lt;TResult&gt;"] --> Nodes["SettingsNodeCollection&lt;TResult&gt;"]
    Nodes --> Node["SettingsNode&lt;TResult&gt;"]
    Node --> Arg["Arguments / IArgument"]
    Node --> Group["SettingsMethodGroup"]
    Group --> Option1["SettingsMethodOption 1"]
    Group --> Option2["SettingsMethodOption 2"]
    Option1 --> OptionArg["Option Arguments"]
```

### 1.1 Core Components

* **[
  `SettingsBuilder<TResult>`](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Settings/Builder/SettingsBuilder.cs)**:
  Coordinates one or more `SettingsNode<TResult>` definitions, exposes `Parse()`, `Execute()`,
  `Execute(Context)`, and `ToXsd()`.
* **[
  `SettingsNode<TResult>`](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Settings/Builder/SettingsNode.cs)**:
  Organizes `IArgument` entries and `SettingsMethodGroup`s, and registers a `.Constructs(...)`
  delegate producing `TResult`.
* **[`Context`](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Settings/Context.cs)**:
  Holds parsed argument instances with typed accessors (`GetInt`, `GetString`, `GetBool`, `Get<T>`),
  mutation (`Set`), and locking (`Lock`).
* **[
  `IArgument`](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Settings/Argument/IArgument.cs)**:
  Implemented by all typed parameter definitions (`IntegerArgument`, `StringArgument`,
  `SingleSelectArgument<T>`, `PathArgument`, `WordArgument`, etc.).

---

## 2. Defining Arguments

Arguments are created using factory methods on
**[Arguments](file:///C:/Users/krystof/Desktop/projects/Libs/NeoKolors/Src/Settings/Arguments.cs)**:

```csharp
using NeoKolors.Settings;

// Integer between 0 and 100 with default 50
var integerArg = Arguments.Integer(min: 0, max: 100, defaultValue: 50);

// String with default value
var stringArg = Arguments.String(defaultValue: "localhost");

// Single selection out of predefined values (first parameter is defaultIndex)
var selectionArg = Arguments.SingleSelect(0, "OptionA", "OptionB", "OptionC");
```

---

## 3. Creating a Settings Builder

```csharp
using NeoKolors.Settings;
using NeoKolors.Settings.Builder;

public record ServerConfig(string Host, int Port);

var builder = new SettingsBuilder<ServerConfig>((in ISettingsNodeCollection<ServerConfig> nodes) =>
    nodes.Node("default", node =>
        node.Argument("host", Arguments.String(defaultValue: "localhost"))
            .Argument("port", Arguments.Integer(min: 1024, max: 65535, defaultValue: 8080))
            .Constructs((in Context ctx) => new ServerConfig(
                ctx.GetString("host"),
                ctx.GetInt("port")
            ))
    )
);

Context context = builder.Parse();
context.Set("port", 9090);

ServerConfig config = builder.Execute(context);
```

---

## 4. Method Groups (`SettingsMethodGroup`)

Use `SettingsMethodGroup` and `SettingsMethodOption` to support alternative configuration
strategies:

```csharp
var authGroup = new SettingsMethodGroup()
    .Argument("secret", Arguments.String())
    .Option("password", opt => opt
        .Argument("pass", Arguments.String(defaultValue: "secret"))
        .OnMerge((in Context target, Context optCtx) => target.Set("secret", optCtx.GetString("pass"))))
    .Option("sshkey", opt => opt
        .Argument("keypath", Arguments.Path())
        .OnMerge((in Context target, Context optCtx) => target.Set("secret", optCtx["keypath"])));
```

Options can also use `.AutoMerges()` to copy all option arguments directly into the parent
`Context`.

---

## 5. XML Reading & XSD Generation

- **`XsdSettingsBuilder`**: Generates an XML Schema (`GetXsd()` / `GetXsd(file)`) from an
  `ISettingsBuilder` or `ISettingsNode`.
- **`XmlSettingsReader<TResult>`**: Populates a `SettingsNode<TResult>` from an XML file via
  `ReadXmlFile(string filePath)`.

---

## 6. Command Modeling (`NeoKolors.Settings.Command`)

`NeoKolors.Settings.Command` provides command-syntax descriptors (`CommandSyntax`, `Usage`,
`FlagInfo`, `ParamInfo`, `SwitchInfo`) and `CommandDispatcher<TResult>` / `CommandNode<TResult>`
scaffolding (note that runtime `Parse`/`Execute` on `CommandDispatcher` and `CommandNode` are
currently unimplemented).
