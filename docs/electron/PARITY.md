---
layer: plan
status: living
ticket: M.LOGS-T115
---
# MindAttic.Log Reader: WPF to Electron parity

One line for each item in the stories of epic M.LOGS-T85: the old source, the Electron counterpart, the result.

**Verdict, 2026-12-23: not at parity. The WPF Reader stays.** At the check, two items failed (Escape on the detail pane,
since fixed by M.LOGS-T131, and `--write-settings-manifest`, since fixed by M.LOGS-T130), the Electron app had no e2e specs, and
`docs/electron/CONTRACT.md` was missing. The owner's note on M.LOGS-T115 makes every item passing a condition of deleting the WPF version.

## How it was checked

- Both deployed apps in `R:\Apps\MindAttic.Log\` (deployed 2026-12-22, after commit `cd9b4c2`) were run side by side and driven
  over the Chrome DevTools protocol against this machine's real SQLite logs, with `Until` fixed so both queried the
  same rows. **run** in the last column means the result was seen that way; **read** means only the code was compared.
- No test suite was run. There are no Electron e2e specs to run (M.LOGS-T133).
- Not exercised: a SQL Server log store (none is configured here; both apps use the same `Reader.Core` code for it),
  and the "no apps found" placeholder (this machine has logs).

WPF sources are under `MindAttic.Log.Reader/`, Electron sources under `src/MindAttic.Log.Reader.Electron/src/`.
`Logs/` is `renderer/pages/Logs/`.

## Headless reader and UiHost (M.LOGS-T90, T93, T95)

| Item | Old source | Electron counterpart | Result |
|---|---|---|---|
| Services in a library without WPF or WebView2 | `Services/*` | `MindAttic.Log.Reader.Core` | Pass (read) |
| WPF Reader still lists apps and queries after the move | `MainWindow.xaml.cs` | unchanged host over `Reader.Core` | Pass (run) |
| `ready` / `onApps`: every app in every store | `MainWindow.OnMessage` | `logreader.apps.list` | Pass (run): 42 apps plus "(every app)" in both |
| `selectApp` saves `LastAppId` | `HandleSelectAppAsync` | `logreader.app.select` | Pass (run) |
| `onSettings` | `MainWindow.OnMessage` | state `logreader.settings` | Pass (run) |
| `query` / `onResults` / `onIssues` | `HandleQueryAsync` | `logreader.logs.query` | Pass (run) |
| `onError`, unknown source key | `MainWindow.OnMessage` | JSON-RPC invalid-params error, shown in the status | Pass (read) |
| No path to rewrite or connection string reaches the page | `ReaderPage` | the same `ReaderPage` | Pass (read) |
| Every method listed in `docs/electron/CONTRACT.md` | (new) | `contract.ts`, `docs/ELECTRON-PORT.md` | **Fail**: the file does not exist (M.LOGS-T135) |
| SPEC names the epic's features and stories | `docs/SPEC.md` | "Electron app" section | Pass (read) |
| `--write-settings-manifest` | `App.xaml.cs` | `UiHost/Program.cs`, before the builder | Pass (run): same printed path form, `settings.json` and manifest as the WPF Reader (M.LOGS-T130) |
| Settings file and app id `MindAttic.Log.Reader` | `Services/ReaderSettings.cs` | the same file through `Reader.Core` | Pass (run) |
| Unhandled errors are recorded | `%TEMP%\mindattic-log-reader-error.log` | MindAttic.Log store `MindAttic.Log.Reader` | Pass (run): renderer and backend errors are in the store |

## App start and connection (M.LOGS-T102)

| Item | Old source | Electron counterpart | Result |
|---|---|---|---|
| Window title, 1200 x 800 | `MainWindow.xaml` | `main/index.ts` | Pass (run) |
| Starts with no backend running and lists the apps | `App.xaml.cs` (in process) | starts `resources\backend\MindAttic.Log.Reader.UiHost.exe` | Pass, with a slow first start (run): about 3.5 minutes and two 90 s timeouts the first time on a busy machine (M.LOGS-T134) |
| Banner when the backend stops, cleared on reconnect | none | kit connection banner | Pass (run): UiHost killed, reconnected in about 6 s, rows kept |
| Closing the window leaves no process | one process | Electron and UiHost both exit | Pass (run) |

## App picker and filters (M.LOGS-T106)

| Item | Old source | Electron counterpart | Result |
|---|---|---|---|
| `appSelect`, choosing an app queries it | `wwwroot/index.html`, `app.js` `selectApp` | `Logs/LogsPage.tsx` `Select` | Pass (run) |
| Last app viewed is selected again at start, without querying | `app.js` `onSettings` | `LogsPage.tsx` | Pass (run) |
| `sourceLabel` | `app.js` | `LogsPage.tsx` | Pass (run) |
| `fSince`, `fUntil` filter the rows | `datetime-local` inputs | `datetime-local` inputs, `Logs/FilterBar.tsx` | Pass (run): same rows |
| `fSince`, `fUntil` calendar and time picker | `datetime-local` inputs | the same native picker, `Logs/FilterBar.tsx` | Pass (run, M.LOGS-T132) |
| A bad time | the input cannot hold one | "Not a time" under the box and in the status | Pass (run) |
| `fLevel` (any), Verbose to Fatal | `index.html` | `FilterBar.tsx` | Pass (run) |
| `fApplication` | `index.html` | `FilterBar.tsx` | Pass (run), with a match and with none |
| `fCategory`, contains | `index.html` | `FilterBar.tsx` | Pass (run) |
| `fSearch`, contains | `index.html` | `FilterBar.tsx` | Pass (run) |
| `fMax`, 1 to 5000, default 500 | `index.html` | `FilterBar.tsx` `NumberBox` | Pass (run) at 7, 500 and 5000 |
| `btnQuery` | `app.js` `runQuery` | `FilterBar.tsx` | Pass (run) |
| Enter queries | none | `FilterBar.tsx` | Pass (run): added in Electron |
| `statusLabel`: row count, "Querying...", errors | `app.js` | `LogsPage.tsx` | Pass (run for the count and an error) |

## Results, issues and detail (M.LOGS-T108)

| Item | Old source | Electron counterpart | Result |
|---|---|---|---|
| `grid` columns, newest first | `index.html`, `app.js` `renderRows` | `Logs/Results.tsx` `DataGrid` | Pass (run): same rows in the same order; Electron prints every timestamp with 7 decimals |
| Level colouring | `app.css` `.level-*` | level badges | Pass (run for Error, read for the rest): Fatal looks like Error, where WPF made it lighter and bold |
| 5000 rows | every row in the DOM | virtualized | Pass (run): 17 rows in the DOM |
| Every app searched at once | `LogQueryService.SearchAsync` | the same | Pass (run) |
| `issues` panel, `issuesTitle`, grouped with counts, hidden when none | `app.js` `renderIssues` | `Logs/Issues.tsx` | Pass (run): same groups and counts |
| Issue tooltip (first seen, sample message) | on the whole row | on the Issue cell | Pass (run) |
| Clicking an issue searches its sample message | `app.js` | `Issues.tsx` | Pass (run): for a multi-line message WPF finds 0 rows and Electron finds them |
| Clicking a row opens its JSON (`detailPane`, `detailContent`) | `app.js` `showDetail` | `Logs/Detail.tsx` | Pass (run): 480 px wide, beside the grid instead of over it |
| `btnCloseDetail` | `index.html` | `Detail.tsx` | Pass (run) |
| Escape closes the detail | none | `Detail.tsx` | Pass (run after the check, M.LOGS-T131): with the date picker open, the first Escape closes only the picker, the second the detail |
| A store that cannot be read | no rows, no error | `Logs/Failures.tsx` names it and why, beside the readable stores' rows | Pass (run, M.LOGS-T136): better than WPF, which still shows nothing |

## Build, release and switch (M.LOGS-T111, T114, T116)

| Item | Old source | Electron counterpart | Result |
|---|---|---|---|
| `R:\Apps\MindAttic.Log\` holds the WPF exe, the UiHost and the Electron exe | `run.ps1` | `.agent/publish.json` `kind: electron` | Pass (run): all three present, the WPF Reader starts |
| `run.ps1` Run starts the Electron app | `run.ps1` | override `Exe` | Pass (read) |
| Parity recorded | (new) | this file | Done, with the failures above |
| Electron is the default, the WPF Reader stays installed | (new) | M.LOGS-T117 | Open, not part of this check |
