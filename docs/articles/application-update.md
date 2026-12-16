# Application update

Tharga.Wpf integrates [Velopack](https://www.nuget.org/packages/Velopack) to keep installed copies of an application current. Updates can run on startup (via the splash), on a recurring timer, or on demand from your own UI.

## Configuration

```csharp
protected override void Options(ThargaWpfOptions options)
{
    options.UpdateSystem = UpdateSystem.Velopack;
    options.UpdateIntervalCheck = TimeSpan.FromHours(1);
    options.UpdateLocation += config => new Uri(config["UpdateUrl"]).ToString();
}
```

| Option | Meaning |
|---|---|
| `UpdateSystem` | `None` (default) or `Velopack`. When `None`, no update checks happen — the splash still shows for branding. |
| `UpdateIntervalCheck` | Time between background checks. `TimeSpan.Zero` (or `null`) disables the timer; updates still happen on startup if you pass `checkForUpdates: true`. The first check fires after one interval (e.g. an hour after launch, not immediately). |
| `UpdateLocation` | A delegate that resolves the URL the Velopack release lives at (the directory containing `RELEASES`). Receives `IConfiguration` so it can read `appsettings.json`. |

## Startup check via splash

```csharp
this.StartMainWindow<MainWindow>(showSplash: true, checkForUpdates: true);
```

The splash appears, Velopack queries the update URL, and if a new release is available the splash stays open (close button hidden, progress bar shown) until the install completes. The progress bar shows the actual download percentage, and the "Downloading version …" message states whether the download is a delta or a full package — mirroring Velopack's own fallback rules (more than 10 deltas, or deltas larger than the full package, mean a full download), so the message matches what is actually downloaded. During a delta update the message also counts the deltas as they finish downloading, on one line that updates in place, then adds a line when they are applied:

```
Downloading version 3.3.1 (delta 1 of 2).    <- becomes (delta 2 of 2)
Applying 2 deltas.
Installing.
```

Velopack downloads up to four deltas at a time and applies them all in one step, so the counter follows finished downloads; a download that fails is not counted. If applying the deltas fails, Velopack falls back to the full package and the line changes to `Downloading version 3.3.1 (full).` On success the application restarts into the new version. On failure the close button reappears with an error message so the user can dismiss the splash and continue running the current version.

A custom `ISplash` implementation can override `SetProgress(int percent)` to receive the download percentage; the default implementation is a no-op, so existing implementations keep working unchanged.

The delta counter reaches a custom `ISplash` through `ReplaceLastInfo(string message)`, which should replace the last message rather than add one. Its default implementation calls `UpdateInfo`, so an implementation that does not override it shows each count as a new line.

## On-demand check

Call `CheckForUpdateAsync` to trigger a silent check from your own code — e.g. from a "Check for updates" menu item:

```csharp
var update = ApplicationBase.GetService<IApplicationUpdateStateService>();
await update.CheckForUpdateAsync(source: "menu");
```

Subscribe to `UpdateInfoEvent` if you want to show your own UI when a new version is found:

```csharp
update.UpdateInfoEvent += (_, args) =>
{
    // args carries version info — show a dialog, a tray balloon, etc.
};
```

`args.ReplacesPrevious` is `true` when the message is the next state of the previous one, such as the next step of the delta counter, so your UI can update that message instead of adding another.

## Periodic timer

When `UpdateIntervalCheck` is set, a background timer calls `UpdateClientApplication` with `silent: true`. The check runs without UI; the splash appears only when an actual update needs to download. If you do not want timer-driven updates, leave `UpdateIntervalCheck` at `TimeSpan.Zero` (or `null`) and use `CheckForUpdateAsync` from your menu.

Only one check runs at a time. A check that starts while another is still running, for example a timer tick during a long download, is skipped and leaves the running check and its splash alone.

> **Changed in 3.1.0.** Before that, a skipped check closed the splash the running check was showing progress in, raised `SplashCompleteEvent`, and released a lock it had never taken. A third check could then run alongside the first, and the first later failed with `SemaphoreFullException`.

## Pre-restart cleanup

Before a Velopack restart, Tharga.Wpf does two things automatically:

1. **Closes all open tabs** via `ITabNavigationStateService.CloseAllTabsAsync`. The restart waits until every tab's `OnCloseAsync` has completed, so asynchronous close work such as saving state finishes first. The dispatch happens on the UI thread.
2. **Releases the single-instance lock** if `AllowMultipleApplications = false` so the updated process can acquire it cleanly.

You don't have to wire either step manually — `ApplicationUpdateStateServiceBase.BeforeRestartAsync` handles both.

> **Changed in 3.1.0.** Before that, the restart waited only until tab closing had started. An `OnCloseAsync` that awaited was cut off when the process exited for the restart.

## About menu pattern

To show version info + "Check for updates" in one panel, open the splash with `checkForUpdates: true, showCloseButton: true`:

```csharp
public ICommand AboutCommand => new RelayCommand(async _ =>
{
    var update = ApplicationBase.GetService<IApplicationUpdateStateService>();
    await update.ShowSplashAsync(checkForUpdates: true, showCloseButton: true);
});
```

The user sees the splash with version + environment, the update check runs, and the close button stays visible so they can dismiss the splash whenever they like.
