# Tutorial: TUI Quick-Start Guide

This tutorial walks you through building your first interactive Text User Interface (TUI)
application using **NeoKolors.Tui**. We will create an interactive counter dashboard with button
clicks, mouse handling, and responsive resizing.

---

## 1. Prerequisites & Installation

Create a new .NET console application targeting .NET 8 or higher:

```bash
dotnet new console -n QuickstartApp
cd QuickstartApp
```

Add the required NeoKolors packages:

```bash
dotnet add package NeoKolors.Common
dotnet add package NeoKolors.Console
dotnet add package NeoKolors.Tui.Core
dotnet add package NeoKolors.Tui.Elements
dotnet add package NeoKolors.Tui.Lifecycle.Apps
```

---

## 2. Setting Up the Main Application (`Program.cs`)

Replace the contents of `Program.cs` with the following code:

```csharp
using System.Text;
using Metriks;
using NeoKolors.Common;
using NeoKolors.Console;
using NeoKolors.Tui.Core;
using NeoKolors.Tui.Elements;
using NeoKolors.Tui.Lifecycle.Apps;

// 1. Ensure UTF-8 output encoding for proper border characters
Console.OutputEncoding = Encoding.UTF8;

// 2. Setup low-level debugging logs (optional)
NKDebug.SetLogAll();
NKDebug.SetFileLogging(LogFileConfig.Replace("./app.log"));

// 3. Reactive state via Signal<T>
var counter = new Signal<int>(0);

// 4. Initialize screen, hit map, dispatchers, and lifecycle host
var initialSize = NKConsole.WindowSize;
var screen = new NKCharScreen(initialSize.X > 0 ? initialSize : new Size2D(80, 24));
var hitMap = new HitMap();
var mouseDispatcher = new ElementsMouseDispatcher();
var host = new AppLifecycleHost();
var loopStrategy = new ThrottledAppLoopStrategy {
    ActiveFps = 60,
    BackgroundFps = 5,
    RenderOnlyWhenDirty = true
};

// 5. Declare the UI builder function
IElement BuildUi() {
    var title = new Text(new AnsiString(
        "Welcome to NeoKolors TUI!",
        new NKStyle(NKColor.FromRgb(0, 220, 180), NKColor.Inherit, NKTextStyles.BOLD)
    ));

    // Reactive text: binds directly to Signal<int> via Func<AnsiString>
    var counterText = new Text((Func<AnsiString>)(() => new AnsiString(
        $"Clicks: {counter.Value}",
        new NKStyle(NKColor.FromRgb(255, 215, 0), NKColor.Inherit)
    )));

    var btn = Button.FromText(
        " [ Click Me ] ",
        onClick: _ => counter.Value++,
        normalStyle: new NKStyle(NKColor.White, NKColor.FromRgb(40, 80, 160), NKTextStyles.BOLD),
        hoverStyle: new NKStyle(NKColor.White, NKColor.FromRgb(60, 120, 240), NKTextStyles.BOLD)
    );

    var box = new Border(
        element: btn,
        style: NKBorderStyle.GetRounded(NKColor.FromRgb(0, 220, 180)),
        padding: new Spacing(Dimension.Chars(1), Dimension.Chars(2))
    );

    return new Flex(
        children: new IElement[] { title, counterText, box },
        direction: FlexDirection.COLUMN,
        justifyContent: JustifyContent.CENTER,
        alignItems: FlexAlign.CENTER,
        gap: 1,
        sizing: new Sizing(Dimension.Chars(screen.Width), Dimension.Chars(screen.Height))
    );
}

// 6. Instantiate the view presenter
var view = new NKAppView(BuildUi(), screen, hitMap);

counter.Changed += () => {
    view.Invalidate();
    loopStrategy.SignalWakeup();
};

// 7. Responsive window resize handling
view.BeforeRender += () => {
    var winSize = NKConsole.WindowSize;
    if (winSize != screen.Size && winSize is { X: > 10, Y: > 10 }) {
        screen.Resize(winSize);
        host.NotifyWindowResized(winSize.X, winSize.Y);
        view.RootElement = BuildUi();
    }
};

// 8. Wire up mouse and keyboard inputs
NKConsole.Mouse += m => {
    mouseDispatcher.Dispatch(hitMap, m);
    view.Invalidate();
    loopStrategy.SignalWakeup();
};

NKConsole.Key += k => {
    if (k.Down && (k.Key == KeyCode.ESCAPE || k.Char is 'q' or 'Q')) {
        host.RequestClose();
    }
};

// 9. Run the application
try {
    NKConsole.HideCursor();
    NKConsole.EnableAltBuffer();
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.ALL;
    NKConsole.StartInputInterception();
    host.Start();

    loopStrategy.Run(host, view);
} finally {
    host.Stop();
    NKConsole.InputDriver.Config.MouseReportLevel = ReportedMouseEvents.NONE;
    NKConsole.StopInputInterception();
    NKConsole.DisableAltBuffer();
    NKConsole.ShowCursor();
}
```

---

## 3. Running the Application

Execute your new TUI application from your terminal:

```bash
dotnet run
```

You can now click the button with your mouse, watch the counter increment, resize your terminal
window to see responsive reflowing, and press `Escape` or `q` to cleanly exit!
