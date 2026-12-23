---
layer: plan
status: living
ticket: M.LOGS-T119
---
# MindAttic.Log Reader: Electron port, callers and inventory

The viewer `MindAttic.Log.Reader.exe` (a WPF window around WebView2 serving `wwwroot/` on
`https://mindattic-log-reader.local/`) becomes `MindAttic.Log.Reader.Electron.exe` with its backend
`resources\backend\MindAttic.Log.Reader.UiHost.exe` (MAT-T732, `mindattic-agent-standard/docs/ELECTRON-STANDARD.md`).
It is a shape-B app: the page's own HTML/JS may move over during the shell swap, restyled with the kit's CSS classes,
and the WebView2 messages below become contract calls. The `MindAttic.Log` library and its NuGet package are not part
of the port: their public API and version do not change.

Searched on 2026-12-19: the workspace `D:\Projects\MindAttic` (no `.gitignore`; scratch copies such as
`.orch-main-check`, `_orch_T3322_check`, `MindAttic.Orchestrator.Legacy`, the generated MindAttic.Docs mirror and
Tickets' SQL dumps left out), `R:\Apps` and Start-menu/desktop shortcuts, Auto.GamePlay's TourGroup and
MindAttic.Scheduler's job files.

## Callers

| Caller | Where | What it uses | Verdict |
|---|---|---|---|
| run.ps1 override | `run.ps1:44-45` | `Exe = 'MindAttic.Log.Reader.exe'`, `Plan` publishing the WPF project | **repointed** in this repo (Release feature): `.agent/publish.json` `kind: electron`, `beside` the WPF project until parity, override `Exe = 'MindAttic.Log.Reader.Electron.exe'` |
| Vault settings manifest | `MindAttic.Log.Reader/App.xaml.cs:21` (`SettingsManifestCommand.TryRun<ReaderSettings>`, the `--write-settings-manifest` switch, `MindAttic.Vault/.../SettingsManifestFile.cs:118`); `Services/ReaderSettings.cs:6-8` (`[SettingsApp("MindAttic.Log.Reader")]`) | app id `MindAttic.Log.Reader`, the headless switch | **kept**: the switch moves to `MindAttic.Log.Reader.UiHost.exe` (standard section 3) and exits before Kestrel; the app id stays |
| Vault ecosystem check | `MindAttic.Vault/MindAttic.Vault.Ecosystem.Tests/Ecosystem.cs:26` | the settings app id `MindAttic.Log.Reader` in `ExpectedApps` | **kept**: same app id, same manifest |
| Settings file | `Services/ReaderSettings.cs:5` | `%APPDATA%\MindAttic\MindAttic.Log.Reader\settings.json` (`LastAppId`, `SqlServerDatabases`) | **kept**: the UiHost reads and writes the same file through Vault |
| MindAttic.Log.Tests | `MindAttic.Log.Tests/MindAttic.Log.Tests.csproj:20` | project reference to `MindAttic.Log.Reader.csproj` (LogQueryService, LogFilter, settings tests) | **kept** until the Headless core feature moves the services into a Core library; then the reference is repointed there |
| Docs and doc comments that say "open it with MindAttic.Log.Reader" | `MindAttic.Orchestrator/src/MindAttic.SideBar.Core/OrchestratorLog.cs:35`, `MindAttic.Orchestrator/run.ps1:1589`, `MindAttic.Browser/src/MindAttic.Browser/BrowserLog.cs:15`, `MindAttic.Tickets/src/MindAttic.Tickets.Desktop/TicketsLog.cs:12`, `MindAttic.Tickets/src/MindAttic.Tickets.Cli/TicketsLog.cs:12`, `MindAttic.Media.Viewer/src/MindAttic.Media.Viewer/ViewerLog.cs:11`, `MindAttic.Media.Viewer/README.md:236`, `MindAttic.Components/docs/overview.md:379`, `MindAttic.Docs/ThinkTank/index.md:238` | the product name only, no exe path | **kept**: the product is still MindAttic.Log Reader; no code launches it |
| Logging | `MindAttic.Log.Reader/App.xaml.cs:27-37` | `%TEMP%\mindattic-log-reader-error.log` for unhandled errors | **kept** for the WPF app until it is deleted; the UiHost logs to MindAttic.Log under `MindAttic.Log.Reader` (standard section 2) |
| WebView2 user data | `MindAttic.Log.Reader/MainWindow.xaml.cs:34-37` | `%LOCALAPPDATA%\MindAttic\MindAttic.Log.Reader\WebView2` | **kept** for the WPF app until it is deleted; Electron uses its own userData, nothing else reads it |

Not found anywhere: a deployed copy or shortcut (`R:\Apps\MindAttic.Log` does not exist yet, so
`mindattic-agent-standard/shared/refresh-shortcuts.ps1` has made none), a TourGroup entry (Auto.GamePlay's
`tours/mindattic.tourgroup.json` has no Log Reader entry; one is added by the Release feature as `kind: "electron"`),
MindAttic.Scheduler jobs, Orchestrator or Launcher code that starts the exe, command-line switches other than
`--write-settings-manifest`, named pipes, mutexes (WPF allows several readers; Electron adds the kit's single-instance
lock), an `x://` protocol (so `createApp` gets no `protocol` and the scaffold used `--no-scheme`) and app-bus source
names. No **shim** is needed: no compiled binary names `MindAttic.Log.Reader.exe`.

### Ids

No tour, test or doc names an element of the Reader yet: the window has one `x:Name`, `Browser`
(`MainWindow.xaml:7`), which is the WebView2 itself and has no Electron counterpart. The page's ids carry over as they
are (`MindAttic.Log.Reader/wwwroot/index.html`), so a future TourGroup entry can name them:

| Id | Line | Element |
|---|---|---|
| `toolbar` | 9 | header holding the app picker |
| `appSelect` | 12 | app select (key `*` is "(every app)") |
| `sourceLabel` | 16 | where the chosen app's logs live |
| `filters` | 20 | filter bar |
| `fSince`, `fUntil` | 21, 22 | datetime-local inputs |
| `fLevel` | 24 | min level select, options `(any)`, `Verbose` ... `Fatal` |
| `fApplication`, `fCategory`, `fSearch` | 34, 35, 36 | text inputs |
| `fMax` | 37 | number input, default 500 |
| `btnQuery` | 38 | Query button |
| `statusLabel` | 39 | row count, "Querying...", errors |
| `issues`, `issuesTitle`, `issuesBody` | 42, 43, 54 | grouped errors panel (hidden when none) |
| `grid`, `gridBody` | 59, 69 | results table |
| `detailPane`, `btnCloseDetail`, `detailContent` | 73, 74, 75 | JSON detail of a clicked row |

## Windows and views

| File | Lines | Notes |
|---|---|---|
| `MindAttic.Log.Reader/MainWindow.xaml` | 9 | one `WebView2` named `Browser`; title `MindAttic.Log Reader`, `Width="1200" Height="800"`, `WindowStartupLocation="CenterScreen"`, no min size |
| `MindAttic.Log.Reader/App.xaml` | 4 | no resources |
| `MindAttic.Log.Reader/wwwroot/index.html` | 80 | toolbar, filter bar, issues panel, results grid, detail pane |
| `MindAttic.Log.Reader/wwwroot/app.js` | 150 | bridge, app picker, filters, grid, issues, detail |
| `MindAttic.Log.Reader/wwwroot/app.css` | 106 | own styles; moves to the kit's CSS class contract and tokens |

`createApp({ window: { width: 1200, height: 800 } })`, title `MindAttic.Log Reader`. WPF sets no minimum, so none is
set. F11 opens dev tools in Debug only (`MainWindow.xaml.cs:47-49`); Electron's dev build has its own.

## Page to host messages (become contract calls)

The page posts `{ action, ... }` with `window.chrome.webview.postMessage` (`app.js:11-13`); `MainWindow.OnMessage`
(`MainWindow.xaml.cs:54-90`) dispatches them. Every one is a read except `selectApp`, which saves `LastAppId`.

| `action` | Sent from | Payload | Host side | Contract |
|---|---|---|---|---|
| `ready` | `app.js:149` | none | `ReaderPage.Project(LogQueryService.DiscoverApps())` keeps the key-to-source map, posts `onApps` then `onSettings` (`:65-72`) | `logreader.apps.list` returns the page sources (key, store, appId, label; never a path or connection string, M.LOGS-T73); the settings move to state |
| `selectApp` | `app.js:21` | `appId` (a source key) | `HandleSelectAppAsync` (`:92-99`): `LastAppId` saved | `logreader.app.select` |
| `query` | `app.js:66` | `sourceKey`, `filter` (`sinceUtc`, `untilUtc`, `minLevel`, `application`, `category`, `searchText`, `maxResults`) | `HandleQueryAsync` (`:101-124`): one source, or `*` searches every source; then `LogIssues.Group` | `logreader.logs.query` returns `{ entries, issues }` |

## Host to page calls (become results, state and events)

`PostAsync` runs `window.mindAtticLogReader.<fn>(json)` (`MainWindow.xaml.cs:126-131`; handlers `app.js:123-143`).

| Function | Pushed when | Becomes |
|---|---|---|
| `onApps` | after `ready` | the result of `apps.list` |
| `onSettings` | after `ready`, always after `onApps` | state path `logreader.settings` (`lastAppId` only, `ReaderPage.For`) |
| `onResults` | after `query` | `entries` in the result of `logs.query` |
| `onIssues` | after `query` | `issues` in the result of `logs.query` |
| `onError` | any handler that threw, an unknown source key | the call's JSON-RPC error |

## The UiHost

`src/MindAttic.Log.Reader.UiHost` serves the contract (M.LOGS-T94). It composes the same services as the WPF
`App.xaml.cs` (Vault files, `ReaderSettings`, `ReaderSettingsStore`, `LogQueryService`), and both hosts run the
page's calls through `MindAttic.Log.Reader.Core/Services/ReaderSession.cs`, which holds what the WPF code-behind
did: the key-to-source map, `LastAppId`, and one source or every source plus `LogIssues.Group`.
The methods, params, results and errors are listed in [electron/CONTRACT.md](electron/CONTRACT.md).

| Method or path | UiHost |
|---|---|
| `logreader.apps.list` | `ReaderSession.ListApps` |
| `logreader.app.select` | `ReaderSession.SelectApp`, then publishes `logreader.settings` again |
| `logreader.logs.query` | `ReaderSession.QueryAsync`; an unknown key or a bad time is a JSON-RPC invalid-params error |
| `logreader.settings` | `SettingsStatePublisher`: published at start and after each select |
