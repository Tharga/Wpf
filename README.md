# Tharga Wpf
[![NuGet](https://img.shields.io/nuget/v/Tharga.Wpf)](https://www.nuget.org/packages/Tharga.Wpf)
![Nuget](https://img.shields.io/nuget/dt/Tharga.Wpf)
[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![GitHub repo Issues](https://img.shields.io/github/issues/Tharga/Wpf?style=flat&logo=github&logoColor=red&label=Issues)](https://github.com/Tharga/Wpf/issues?q=is%3Aopen)

**Docs:** [wpf.tharga.net](https://wpf.tharga.net)

This package is a basic toolset for WPF applications.

**Supported frameworks:** `net10.0-windows` and `net11.0-windows` (`Tharga.License`: `net10.0` and `net11.0`).

## Features
- [MVVM binding helper](#mvvm-binding-helper)
- [Built in .NET IOC](#built-in-net-ioc)
- [Single Instance](#single-instance)
- [Window Management](#window-management)
- [Remember window location](#remember-window-location)
- [TabNavigator](#tabnavigator)
- [Splash Screen](#splash-screen)
- [*ClickOnce* application update](#clickonce-application-update)
- [Custom Exception handling](#custom-exception-handling)
- [License Server Check](#license-server-check)

The sample uses *Fluent.Ribbon* but any package can be used since MainWindow does not need any base class.

## Testing
The solution includes xUnit test projects for both `Tharga.Wpf` and `Tharga.License`. Run all tests with:

```bash
dotnet test -c Release
```

## Get started
Set App.xaml to inherit from `ApplicationBase`.

```
<wpf:ApplicationBase
    ...
    xmlns:wpf="clr-namespace:Tharga.Wpf;assembly=Tharga.Wpf"
>
```

Override the methods *Register* to register services in the IOC.
Also override *Options* to configure options.

```
public partial class App
{
    protected override void Register(HostBuilderContext context, IServiceCollection services)
    {
        services.AddTransient<MyService>();
    }

    protected override void Options(ThargaWpfOptions thargaWpfOptions)
    {
        thargaWpfOptions.ApplicationShortName = "Sample";
        thargaWpfOptions.ApplicationFullName = "Tharga Wpf Sample Application";
    }
}
```

The *MainWindow* can inherit from any class like for instance *RibbonWindow*.

## MVVM binding helper
To bind a *View* with a *ViewModel* add this section in the View.xaml.

`DataContext="{wpf:ViewModelProvider local:MyViewModel}"`

## Built in .NET IOC
Tharga.WPF uses the built in .NET IOC with IServiceCollection and IServiceProvider.

### View Model dependency injection
Injection can be done in the ViewModel constructor for all registered service. To have the ViewModel it self registered, do it manually in the *Register* in *App.xaml.cs* or by adding the interface *Tharga.Wpf.IViewModel*.

### View dependency injection
There is no support for injecting services into the View directly. To use resources this method can be used.

`var myService = ApplicationBase.GetService<MyService>();`

## Single Instance

Prevent multiple instances of the application from running. When a second instance is started, it signals the existing instance to show itself (even if hidden to the system tray) and then exits without constructing its own window.

```csharp
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.AllowMultipleApplications = false;
}
```

The lock is **machine-wide** and keyed off `ApplicationFullName`, so it holds across Windows sessions (fast user switching, RDP), while two builds with different full names can still run side by side.

Two behaviour fixes landed in **2.4.0**: the lock was previously scoped to the Windows session rather than the machine, and a suppressed second instance still ran its main-window constructor. See [the single-instance article](https://wpf.tharga.net/articles/single-instance) for what changed and whether it affects you.

This works with the Velopack update system — the single-instance lock is automatically released before an update restart.

## Window Management

### Close behavior

By default, closing the window (X button) and calling `ApplicationBase.Close()` exits the application. To have the X button hide the window to the system tray instead:

```csharp
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.HideOnClose = true;
}
```

| Action | HideOnClose = false | HideOnClose = true |
|--------|--------------------|--------------------|
| X button | Exit | Hide to tray |
| `ApplicationBase.Close(CloseMode.Soft)` | Exit gracefully | Exit gracefully |
| `ApplicationBase.Close(CloseMode.Force)` | Exit immediately | Exit immediately |
| `ApplicationBase.Hide()` | Hide to tray | Hide to tray |

`ApplicationBase.Hide()` is always available regardless of `HideOnClose` — use it for a "Minimize to tray" menu item.

### Startup window state

Control how the window appears on startup:

```csharp
thargaWpfOptions.StartupWindowState = StartupWindowState.Last; // default
```

| Value | Behavior |
|-------|----------|
| `Last` | Restore the saved state, including hidden (tray) |
| `Normal` | Always start in normal window state |
| `Maximized` | Always start maximized |
| `Minimized` | Always start minimized |
| `Hidden` | Always start hidden in the system tray |

### Window size and position safety

Saved window locations are validated both when they are loaded and whenever the display setup changes (a monitor is connected, disconnected, or the resolution changes). The framework validates that:
- Width and height are at least 200x150 — smaller values are replaced with defaults
- The window is visible on at least one connected monitor — if not, it is moved to the center of the primary screen, with its size clamped to that screen's work area so it is always fully on-screen

Locations are compared in WPF device-independent units, with each monitor's work area converted using that monitor's DPI, so the checks also hold on displays scaled above 100%. Changed in 3.1.0: before that, a window could restore off-screen on a scaled display.

Windows left on a disconnected monitor are recovered automatically: display changes are picked up while the application is running (debounced, and only for windows in normal state — Windows re-places maximized and minimized windows itself), and the rescued position is persisted. Negative coordinates from monitors placed left of or above the primary are valid and preserved.

## Remember window location
To remember the location of any window, simply add this statement in the constructor of the window.
`ApplicationBase.GetService<IWindowLocationService>().Monitor(this, nameof(MyWindow));`

The state and location of the window will be saved and restored when the window is reopened.

## TabNavigator
The *TabNavigatorView* is a container view that holds tab view items. It is built for the main window to easily display tab views, handle *title*, *CanClose* and manage rules for multiple tabs of the same types.

Add this control on the main window.
`<tabNavigator:TabNavigatorView />`

To create a tab, start by creating a *User Control* and change the base class from *UserControl* to *TabView* (in namespace Tharga.Wpf.TabNavigator) in the xaml-file.

When running the application, instances of this *TabView* can be added dynamically to the *TabNavigatorView*.

Example of opening a tab view in the main view model at startup.
```
public MainWindowViewModel(ITabNavigationStateService tabNavigationStateService)
{
    tabNavigationStateService.OpenTab<MyTabView>();
}
```

You can also bind a command to open tabs. (You have to inject an instance of ITabNavigationStateService to the command.)
```
public ICommand NewTabCommand => new OpenTabComamnd<MyTabView>(_tabNavigationStateService);
```

The *TabView* have some properties and methods that can be overridden...
```
public partial class MyTabView
{
    public override string DefaultTitle => "Some title";
    public override bool AllowMultiple => true;
    public override bool AllowClose => true;
```
The properties *CanClose* and *Title* can be changed at any time.

The option *AllowTabsWithSameTitles* can be set in *App.xaml.cs*. It will block tabs with the same titles from beeing created.
For this to work you will have to provice the name of the title when creating the tab. Ex `tabNavigationStateService.OpenTab<MyTabView>("My title here");`.
Therefore it currently does not work with the `OpenTabComamnd<T>`, you will have to use the *RelayCommand* of you want to use this feature.

Example of relay command with title.
```
public ICommand NewTabCommand => new RelayCommand(_ => _tabNavigationStateService.OpenTab<MyTabView>("My Tab"), _ => true);
```

## Splash Screen
A splash screen is shown during application startup and update checks. By default it uses a built-in teal image.

### Triggering the splash
The splash is **not** shown automatically. Three ways to trigger it:

1. **Canonical** — `AppExtensions.StartMainWindow<T>` does everything (window registration, splash, tray icon, close behaviour, startup visibility):
   ```csharp
   private void Application_Startup(object sender, StartupEventArgs e)
   {
       this.StartMainWindow<MainWindow>(showSplash: true, checkForUpdates: true);
   }
   ```
2. **Manual** — call `IApplicationUpdateStateService.ShowSplashAsync` from your startup code for full control:
   ```csharp
   var update = ApplicationBase.GetService<IApplicationUpdateStateService>();
   await update.ShowSplashAsync(checkForUpdates: true);  // auto-closes after a short delay when no update is found
   ```
3. **About-style** — pass `showCloseButton: true` so the splash stays open until the user dismisses it (e.g. from an About menu):
   ```csharp
   await update.ShowSplashAsync(checkForUpdates: false, showCloseButton: true, checkForLicense: true);
   ```

### Choosing a built-in image
Set `SplashCreator` to return a `Splash` with a different image from `SplashImageLibrary`:

```csharp
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.SplashCreator = data => new Splash(data with
    {
        ImagePath = SplashImageLibrary.Blue
    });
}
```

Available built-in images:
- Light: `Blue`, `Green`, `GreenTransparent`, `Orange`, `Red`, `RedTransparent`, `Teal`, `TealTransparent`, `White`, `Yellow`
- Dark (needs a light foreground brush — see below): `Colours`, `Fire`, `Mosaik`, `Prism`, `Silicon`

### Foreground color
The built-in `Splash` overlays text (`FullName`, `Environment`, `Version`, `ExeLocation`, messages, hyperlinks, close button) on the background image. By default WPF uses a dark foreground brush, which is unreadable on a dark image. Set `SplashForeground` to a bright brush so the text remains visible:

```csharp
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.SplashCreator = data => new Splash(data with
    {
        ImagePath = SplashImageLibrary.Silicon
    });
    thargaWpfOptions.SplashForeground = Brushes.White;
}
```

The same effect can be achieved per-splash by setting `SplashData.Foreground` inside `SplashCreator`. When not set, the WPF default foreground is used (no behaviour change for existing consumers).

### Using a custom image
Point `ImagePath` to any image file. The image should be a **PNG** at **500 x 309 pixels**. Use a transparent PNG if you want the splash window background to show through.

To use an image bundled in your application, add the image file to your project (e.g. `Images/splash.png`) with **Build Action** set to **Resource**, then reference it with a pack URI:

```csharp
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.SplashCreator = data => new Splash(data with
    {
        ImagePath = "pack://application:,,,/MyApp;component/Images/splash.png"
    });
}
```

### Replacing the splash window entirely
To use a completely custom splash window, implement `ISplash` and return it from `SplashCreator`:

```csharp
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.SplashCreator = data => new MyCustomSplash(data);
}
```

### Update behavior
When an application update is detected, the splash screen stays open with a progress bar and the close button hidden, so the user knows an update is in progress. With the Velopack update system the progress bar shows the actual download percentage, and the status message states whether a delta or a full package is downloaded — matching Velopack's own fallback decision. During a delta update the message counts the deltas as they finish downloading, on one line that updates in place: `Downloading version 3.3.1 (delta 1 of 2).` becomes `(delta 2 of 2)`, then `Applying 2 deltas.` follows on a new line. If Velopack falls back to the full package, the line changes to `(full)`. If the update fails, the close button reappears with an error message.

A custom `ISplash` receives the counter through `ReplaceLastInfo(string message)`. Its default implementation calls `UpdateInfo`, so an existing implementation keeps working and shows each count as a new line.

## ClickOnce application update
This features uses [Velopack](https://www.nuget.org/packages/Velopack) for updates.

To get started register the options *UpdateSystem*, *UpdateIntervalCheck* and *UpdateLocation*.

#### UpdateSystem
Select between None and Velopack.

#### UpdateIntervalCheck
The interval between checks. If the interval is set to 1 hour, the first check will be done after one hour.
If the checks should be performed at startup, use the *checkForUpdates* in *ShowSplashAsync* or call *CheckForUpdateAsync* on application startup.

#### UpdateLocation
This address should point to the location of the Velopack release (the location of the *RELEASES*-file).

Example of registration.
```
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.UpdateSystem = UpdateSystem.Velopack;
    thargaWpfOptions.UpdateIntervalCheck = TimeSpan.Zero;
    thargaWpfOptions.UpdateLocation += _ => new Uri("https://server-address.com/api/ClientUpdate");
}
```

Checks for updates can also be made manually by calling *CheckForUpdateAsync* in *IApplicationUpdateStateService*.

## License Server Check
Make api calls to a license server to check if the application has a valid license.

#### LicenseServerLocation
The endpoint that will be called is *license/check*. You can implement it yourself, or use the models and *ISigningService* in *Tharga.License* to implement it in your API.

A license is accepted only when the *license/check* response is signed with the key set in *LicensePublicKey* and returns the request's *RequestKey*, *ApplicationName* and *MachineFingerprint* value unchanged.

Example of registration.
```
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.LicenseServerLocation += _ => "https://server-address.com/api";
}
```

#### LicensePublicKey
The public key that the license server signs its responses with. It is required whenever *LicenseServerLocation* is set. The client verifies the *license/check* response against this key only and never requests a key from the server. If it is not set, or the delegate returns no key, the license is reported as not valid and the server is not called.

The server must sign with a fixed key pair that it keeps between starts, not a new one each time it starts. The key is *Modulus* and *Exponent*, base64.

Example of registration.
```
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.LicensePublicKey = config => new RsaPublicKey
    {
        Modulus = config["LicensePublicKey:Modulus"],
        Exponent = config["LicensePublicKey:Exponent"]
    };
}
```

#### Upgrading to 3.0
Version 3.0 no longer requests the public key from *license/key*. Before 3.0 that was the default, and a server that answered at the configured address, or anything that could redirect it, could hand out its own key and sign its own responses. To upgrade:
1. Make the license server sign with a fixed key pair that it keeps between starts.
2. Set *LicensePublicKey* in the client to that key pair's public key.

Without step 2, every license check reports the license as not valid. See [GHSA-6q43-4qx5-7gqw](https://github.com/Tharga/Wpf/security/advisories/GHSA-6q43-4qx5-7gqw).

## Custom Exception handling
Custom exception handlers should implement `IExceptionHandler<T>` where T is an Exception.
It is registered in the *Options* method of *App.xaml.cs*.

Example of a handler for the exception type *InvalidOperationException*.
```
public class InvalidOperationExceptionHandler : IExceptionHandler<InvalidOperationException>
{
    public void Handle(Window mainWindow, InvalidOperationException exception)
    {
        MessageBox.Show(mainWindow, $"This is a custom error handler for '{exception.Message}'.", exception.GetType().Name);
    }
}
```

Example of registration.
```
protected override void Options(ThargaWpfOptions thargaWpfOptions)
{
    thargaWpfOptions.RegisterExceptionHandler<InvalidOperationExceptionHandler, InvalidOperationException>();
}
```