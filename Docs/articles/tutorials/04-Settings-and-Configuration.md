# Tutorial: Type-Safe Settings & XML Schemas (`NeoKolors.Settings`)

`NeoKolors.Settings` lets you define strongly typed configuration trees with validated arguments, mutually exclusive method groups, result constructors, and automatic XML/XSD schema generation and parsing.

---

## 1. Prerequisites

```bash
dotnet new console -n SettingsTutorial
cd SettingsTutorial
dotnet add package NeoKolors.Settings
```

---

## 2. Defining a Result Record & Configuration Tree

Suppose our application needs an `AppConfig` object built from validated settings: host, port, verbosity, and an authentication mode (`ApiKey` or `Basic`) selected via a `SettingsMethodGroup`.

```csharp
using NeoKolors.Settings;
using NeoKolors.Settings.Argument;
using NeoKolors.Settings.Builder;

public record AppConfig(string Host, int Port, string AuthSummary);

public static class Program {
    public static void Main() {
        var builder = new SettingsBuilder<AppConfig>((in ISettingsNodeCollection<AppConfig> nodes) =>
            nodes.Node("server", node =>
                node.Argument("host", Arguments.String(defaultValue: "localhost"))
                    .Argument("port", Arguments.Integer(min: 1, max: 65535, defaultValue: 8080))
                    .Group("auth", g => g
                        .Option("api-key", opt => opt
                            .Argument("key", Arguments.String(minLength: 8, defaultValue: "dev-token-1234"))
                            .AutoMerges())
                        .Option("basic", opt => opt
                            .Argument("username", new WordArgument(minLength: 3, defaultValue: "admin"))
                            .Argument("password", Arguments.String(minLength: 6, defaultValue: "secret"))
                            .OnMerge((in Context target, Context optionCtx) => {
                                target.Add("authUser", optionCtx["username"]);
                            })))
                    .Constructs((in Context ctx) => {
                        string host = ctx.GetString("host");
                        int port    = ctx.GetInt("port");
                        string auth = ctx.Contains("key")
                            ? $"ApiKey({ctx.GetString("key")[..4]}...)"
                            : $"Basic({ctx.GetString("authUser")})";

                        return new AppConfig(host, port, auth);
                    })
            )
        );

        // Parse into Context, update values, and Execute()
        Context ctx = builder.Parse();
        ctx.Set("host", "api.example.com");
        ctx.Set("port", 9000);

        AppConfig config = builder.Execute(ctx);
        Console.WriteLine(config);
    }
}
```

---

## 3. Built-in `Arguments` Factories

Use `NeoKolors.Settings.Arguments` to construct validated `IArgument` instances:

| Factory | Underlying Type | Key Constraints |
| :--- | :--- | :--- |
| `Arguments.Bool()` | `BoolArgument` | Parses standard boolean strings |
| `Arguments.Integer(min, max, defaultValue)` | `IntegerArgument` | Also `UInteger`, `Long`, `ULong`, `Float`, `Double` |
| `Arguments.String(minLength, maxLength, ...)` | `StringArgument` | Character-class toggles (`allowSpaces`, `allowNumbers`, `customValidate`) |
| `Arguments.Path(defaultValue, allowedPathType)` | `PathArgument` | `FILE`, `DIRECTORY`, `NOT_EXISTING` flags |
| `Arguments.SingleSelect(...)` / `SingleSelectEnum<T>()` | `SingleSelectArgument<T>` | Single choice from fixed options or enum |
| `Arguments.MultiSelect(...)` / `MultiSelectEnum<T>()` | `MultiSelectArgument<T>` | Multiple choices |
| `Arguments.SelectionList(...)` / `SelectionListEnum<T>()` | `SelectionListArgument<T>` | Ordered/selectable option list |

Every argument implements `IArgument` (and `IParsableArgument` / `IXsdArgument`), allowing string parsing with typed validation exceptions (`ArgumentInputFormatException`, `InvalidArgumentInputException`).

---

## 4. Exporting XSD Schemas & Reading XML Config Files

`SettingsBuilder<TResult>` and `XsdSettingsBuilder` can generate an XML Schema (`.xsd`) directly from your node definition, and `XmlSettingsReader<TResult>` can populate a `SettingsNode<TResult>` from an XML file:

```csharp
var serverNode = new SettingsNode<AppConfig>(n =>
    n.Argument("host", Arguments.String(defaultValue: "localhost"))
     .Argument("port", Arguments.Integer(min: 1, max: 65535, defaultValue: 8080))
     .Constructs((in Context ctx) => new AppConfig(ctx.GetString("host"), ctx.GetInt("port"), "None"))
);

// Generate XSD directly from the builder or node
string xsd = builder.ToXsd();
File.WriteAllText("server-config.xsd", xsd);

var xsdBuilder = new XsdSettingsBuilder("urn:my-app:config", serverNode, root: "server");
xsdBuilder.GetXsd("server-node.xsd");

// Read values from an XML file into a SettingsNode<AppConfig>
var reader = new XmlSettingsReader<AppConfig>(serverNode);
reader.ReadXmlFile("server-config.xml");
AppConfig loaded = serverNode.Execute();
```

---

## Next Steps

- [Settings Overview](../../../Src/Settings/Docs/Settings-Overview.md)
- [Tutorial 5: TUI Quick-Start App](../../../Src/Tui/Docs/Tutorial-Quickstart.md)
