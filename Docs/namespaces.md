---
uid: NeoKolors.Common
summary: *content
---

`NeoKolors.Common` namespace is the foundation for the NeoKolors ecosystem. It provides optimized primitives,
structures, and utilities for working with console colors, styles, ANSI sequences, and advanced graphic rendering
formats like Sixel.

---
uid: NeoKolors.Console
summary: *content
---

`NeoKolors.Console` contains the primary output driver, input processor, log management framework, and exception
formatter for the NeoKolors ecosystem. It provides low-level terminal controls combined with advanced diagnostics.

---
uid: NeoKolors.Console.Driver
summary: *content
---

`NeoKolors.Console.Driver` contains implementations of IO drivers for VT communications for different platforms.

---
uid: NeoKolors.Console.Ansi
summary: *content
---

`NeoKolors.Console.Ansi` contains structures for handling ANSI escape sequences.

---
uid: NeoKolors.Extensions
summary: *content
---

`NeoKolors.Extensions` contains extension methods for strings, characters, enumerables, 2D arrays, spans, numeric values, and naming case conversions.

---
uid: NeoKolors.Settings
summary: *content
---

`NeoKolors.Settings` provides core context and argument factory types (`Arguments`, `Context`) for type-safe configuration parsing.

---
uid: NeoKolors.Settings.Argument
summary: *content
---

`NeoKolors.Settings.Argument` contains strongly typed argument definitions, constraints, and validation rules (`IArgument`, `StringArgument`, `IntegerArgument`, `SingleSelectArgument<T>`, etc.).

---
uid: NeoKolors.Settings.Builder
summary: *content
---

`NeoKolors.Settings.Builder` provides the hierarchical builder engine (`SettingsBuilder<TResult>`, `SettingsNode<TResult>`, `SettingsMethodGroup`, `XmlSettingsReader<TResult>`, `XsdSettingsBuilder`).

---
uid: NeoKolors.Settings.Command
summary: *content
---

`NeoKolors.Settings.Command` provides command-syntax modeling and dispatching abstractions (`CommandDispatcher<TResult>`, `CommandNode<TResult>`, `CommandSyntax`).

---
uid: NeoKolors.Tui
summary: *content
---

`NeoKolors.Tui` is the metapackage combining `NeoKolors.Tui.Core`, `NeoKolors.Tui.Elements`, `NeoKolors.Tui.Fonts`, `NeoKolors.Tui.Fonts.Assets`, and generators.

---
uid: NeoKolors.Tui.Core
summary: *content
---

`NeoKolors.Tui.Core` contains the rendering engine (`NKCharCanvas`, `NKCharScreen`, `NKInlineScreen`, `RenderContext`), layout primitives (`Dimension`, `Sizing`, `Spacing`), reactivity (`Signal<T>`, `Bindable<T>`), styling (`NKBorderStyle`, `NKTableStyle`, `IColoringStrategy`), and `HitMap`.

---
uid: NeoKolors.Tui.Widgets
summary: *content
---

`NeoKolors.Tui.Widgets` contains high-level inline console widget helpers (`NKWidgets`, `StatusContext`, `ProgressContext`) powered by `NeoKolors.Tui.Lifecycle.Inline`.

---
uid: NeoKolors.Tui.Lifecycle.Core
summary: *content
---

`NeoKolors.Tui.Lifecycle.Core` provides the foundational lifecycle state machine (`LifecycleController`), timing (`FrameClock`, `FixedTimestepAccumulator`, `DeltaTime`), contracts, and `SceneStack<TContext>`.

---
uid: NeoKolors.Tui.Lifecycle.Apps
summary: *content
---

`NeoKolors.Tui.Lifecycle.Apps` provides interactive TUI application hosting (`AppLifecycleHost`, `NKAppView`, `ThrottledAppLoopStrategy`, `LazyAppLoopStrategy`).

---
uid: NeoKolors.Tui.Lifecycle.Inline
summary: *content
---

`NeoKolors.Tui.Lifecycle.Inline` provides inline terminal rendering hosts (`InlineLifecycleHost`, `InlineContext`) for live-updating console output without an alternate buffer.

---
uid: NeoKolors.Tui.Lifecycle.Game2D
summary: *content
---

`NeoKolors.Tui.Lifecycle.Game2D` provides the 2D terminal game loop (`Game2DLoop`), camera (`Camera2D`), scene stack (`Game2DSceneStack`), and multi-stage rendering pipeline (`Render2DPipeline`).

---
uid: NeoKolors.Tui.Lifecycle.Game3D
summary: *content
---

`NeoKolors.Tui.Lifecycle.Game3D` houses planned 3D terminal rendering and viewport abstractions.

---
uid: NeoKolors.Tui.Fonts
summary: *content
---

`NeoKolors.Tui.Fonts` contains the font rendering and serialization system for the NeoKolors TUI framework.

---
uid: NeoKolors.Tui.Fonts.Xml
summary: *content
---

`NeoKolors.Tui.Fonts.Xml` contains the common XML serialization and deserialization class system for the 
NeoKolors TUI NKFont framework.

---
uid: NeoKolors.Tui.Fonts.Xml.V3
summary: *content
---

`NeoKolors.Tui.Fonts.Xml.V3` contains the XML serialization and deserialization class system for the 
NeoKolors TUI NKFont V3 framework.

---
uid: NeoKolors.Tui.Fonts.Assets
summary: *content
---

`NeoKolors.Tui.Fonts.Assets` contains the font assets for the NeoKolors TUI framework.

---
uid: NeoKolors.Tui.Fonts.Build
summary: *content
---

`NeoKolors.Tui.Fonts.Build` contains the MSBuild task system for the NeoKolors TUI NKFont framework.

---
uid: NeoKolors.Tui.Generators
summary: *content
---

`NeoKolors.Tui.Generators` contains different source generators for the NeoKolors TUI framework.

---
uid: NeoKolors.Tui.Elements
summary: *content
---

`NeoKolors.Tui.Elements` contains the element classes for the NeoKolors TUI framework.

---
uid: NeoKolors.Tui.Styles
summary: *content
---

`NeoKolors.Tui.Styles` contains the style classes for the NeoKolors TUI framework.