---
layer: plan
status: living
ticket: M.LOGS-T115
---
# MindAttic.Log Reader: WPF to Electron parity

One line for each item in the stories of epic M.LOGS-T85: the old source, the Electron counterpart, the result.

**Verdict, 2026-12-23: not at parity. The WPF Reader stays.** At the check, two items failed (Escape on the detail pane,
since fixed by M.LOGS-T131, and `--write-settings-manifest`, since fixed by M.LOGS-T130), the Electron app had no e2e specs
(written since, M.LOGS-T133, not run yet), and `docs/electron/CONTRACT.md` was missing (written since, M.LOGS-T135). The owner's
note on M.LOGS-T115 makes every item passing a condition of deleting the WPF version.

## How it was checked

- Both deployed apps in `R:\Apps\MindAttic.Log\` (deployed 2026-12-22, after commit `cd9b4c2`) were run side by side and driven
  over the Chrome DevTools protocol against this machine's real SQLite logs, with `Until` fixed so both queried the
  same rows. **run** in the last column means the result was seen that way; **read** means only the code was compared.
- No test suite was run.
- Not exercised: a SQL Server log store (none is configured here; both apps use the same `Reader.Core` code for it),
  and the "no apps found" placeholder (this machine has logs; now e2e "no app at all says where...").

## The e2e specs

**Checked by** names what repeats each check. **e2e** is a test in `src/MindAttic.Log.Reader.Electron/e2e/reader.spec.ts`
(M.LOGS-T133). It drives the built Electron app on log stores it makes in a temp folder, with the settings redirected there, so
no real log or setting is opened. **The specs have not been run yet.** They run only when the owner asks, with the Electron Log
Reader closed (its UiHost runs once per user; the WPF Reader may stay open):

```powershell
cd D:\Projects\MindAttic\MindAttic.Log\src\MindAttic.Log.Reader.Electron
npm run test:e2e
```

**OWNER** marks what no spec can check: only the owner can tick it.

WPF sources are under `MindAttic.Log.Reader/`, Electron sources under `src/MindAttic.Log.Reader.Electron/src/`.
`Logs/` is `renderer/pages/Logs/`.

## Headless reader and UiHost (M.LOGS-T90, T93, T95)

| Item | Old source | Electron counterpart | Result | Checked by |
|---|---|---|---|---|
| Services in a library without WPF or WebView2 | `Services/*` | `MindAttic.Log.Reader.Core` | Pass (read) | e2e "the services need neither WPF nor WebView2..." |
| WPF Reader still lists apps and queries after the move | `MainWindow.xaml.cs` | unchanged host over `Reader.Core` | Pass (run) | **OWNER**: open the WPF Reader and query an app |
| `ready` / `onApps`: every app in every store | `MainWindow.OnMessage` | `logreader.apps.list` | Pass (run): 42 apps plus "(every app)" in both | e2e "the picker lists every app..."; **OWNER**: an app in a real SQL Server log database (none is configured here) |
| `selectApp` saves `LastAppId` | `HandleSelectAppAsync` | `logreader.app.select` | Pass (run) | e2e "choosing an app queries it..." |
| `onSettings` | `MainWindow.OnMessage` | state `logreader.settings` | Pass (run) | e2e "choosing an app queries it..." |
| `query` / `onResults` / `onIssues` | `HandleQueryAsync` | `logreader.logs.query` | Pass (run) | e2e "every app is searched at once", e2e "errors are grouped into issues..." |
| `onError`, unknown source key | `MainWindow.OnMessage` | JSON-RPC invalid-params error, shown in the status | Pass (read) | e2e "an empty store is no failure..." and e2e "a SQL Server app shows its server..." |
| No path to rewrite or connection string reaches the page | `ReaderPage` | the same `ReaderPage` | Pass (read) | e2e "the picker lists every app..." and e2e "each is named with the reason..." |
| Every method listed in `docs/electron/CONTRACT.md` | (new) | `contract.ts`, `docs/ELECTRON-PORT.md` | Pass (read): written since the check (M.LOGS-T135) | e2e "CONTRACT.md lists every method..." |
| SPEC names the epic's features and stories | `docs/SPEC.md` | "Electron app" section | Pass (read) | e2e "CONTRACT.md lists every method..." |
| `--write-settings-manifest` | `App.xaml.cs` | `UiHost/Program.cs`, before the builder | Pass (run): same printed path form, `settings.json` and manifest as the WPF Reader (M.LOGS-T130) | e2e "--write-settings-manifest seeds..." |
| Settings file and app id `MindAttic.Log.Reader` | `Services/ReaderSettings.cs` | the same file through `Reader.Core` | Pass (run) | e2e "choosing an app queries it..." |
| Unhandled errors are recorded | `%TEMP%\mindattic-log-reader-error.log` | MindAttic.Log store `MindAttic.Log.Reader` | Pass (run): renderer and backend errors are in the store | e2e "the page's errors and the UiHost's output..." |

## App start and connection (M.LOGS-T102)

| Item | Old source | Electron counterpart | Result | Checked by |
|---|---|---|---|---|
| Window title, 1200 x 800 | `MainWindow.xaml` | `main/index.ts` | Pass (run) | e2e "opens as MindAttic.Log Reader..." |
| Starts with no backend running and lists the apps | `App.xaml.cs` (in process) | starts `resources\backend\MindAttic.Log.Reader.UiHost.exe` | Pass, with a slow first start (run): about 3.5 minutes and two 90 s timeouts the first time on a busy machine; it now waits up to 240 s (M.LOGS-T134) | every e2e group starts this way, on the Debug UiHost; **OWNER**: a first start of the deployed app after a deploy |
| Banner when the backend stops, cleared on reconnect | none | kit connection banner | Pass (run): UiHost killed, reconnected in about 6 s, rows kept | e2e "is started again when it stops..." |
| Closing the window leaves no process | one process | Electron and UiHost both exit | Pass (run) | e2e "ends with the window..." |

## App picker and filters (M.LOGS-T106)

| Item | Old source | Electron counterpart | Result | Checked by |
|---|---|---|---|---|
| `appSelect`, choosing an app queries it | `wwwroot/index.html`, `app.js` `selectApp` | `Logs/LogsPage.tsx` `Select` | Pass (run) | e2e "choosing an app queries it..." |
| Last app viewed is selected again at start, without querying | `app.js` `onSettings` | `LogsPage.tsx` | Pass (run) | e2e "opens as MindAttic.Log Reader..." |
| `sourceLabel` | `app.js` | `LogsPage.tsx` | Pass (run) | e2e "opens as MindAttic.Log Reader...", e2e "the picker lists every app..." |
| `fSince`, `fUntil` filter the rows | `datetime-local` inputs | `datetime-local` inputs, `Logs/FilterBar.tsx` | Pass (run): same rows | e2e "Since and Until are native..." |
| `fSince`, `fUntil` calendar and time picker | `datetime-local` inputs | the same native picker, `Logs/FilterBar.tsx` | Pass (run, M.LOGS-T132) | e2e "Since and Until are native..." (the kind of input); **OWNER**: the calendar opens and picks a time (Windows draws it outside the page) |
| A bad time | the input cannot hold one | the same native input since M.LOGS-T132, so it cannot hold one either | Pass (read) | e2e "Since and Until are native..." |
| `fLevel` (any), Verbose to Fatal | `index.html` | `FilterBar.tsx` | Pass (run) | e2e "Min level keeps..." |
| `fApplication` | `index.html` | `FilterBar.tsx` | Pass (run), with a match and with none | e2e "Application, Category and Message filter..." |
| `fCategory`, contains | `index.html` | `FilterBar.tsx` | Pass (run) | e2e "Application, Category and Message filter..." |
| `fSearch`, contains | `index.html` | `FilterBar.tsx` | Pass (run) | e2e "Application, Category and Message filter..." |
| `fMax`, 1 to 5000, default 500 | `index.html` | `FilterBar.tsx` `NumberBox` | Pass (run) at 7, 500 and 5000 | e2e "opens as MindAttic.Log Reader...", e2e "Max takes 1 to 5000..." |
| `btnQuery` | `app.js` `runQuery` | `FilterBar.tsx` | Pass (run) | every e2e query |
| Enter queries | none | `FilterBar.tsx` | Pass (run): added in Electron | e2e "Enter in a filter box queries" |
| `statusLabel`: row count, "Querying...", errors | `app.js` | `LogsPage.tsx` | Pass (run for the count and an error) | e2e "the grid shows the same columns..." (count), e2e "each is named with the reason..." ("Querying..."), e2e "a SQL Server app shows its server..." (error) |

## Results, issues and detail (M.LOGS-T108)

| Item | Old source | Electron counterpart | Result | Checked by |
|---|---|---|---|---|
| `grid` columns, newest first | `index.html`, `app.js` `renderRows` | `Logs/Results.tsx` `DataGrid` | Pass (run): same rows in the same order; Electron prints every timestamp with 7 decimals | e2e "the grid shows the same columns..." |
| Level colouring | `app.css` `.level-*` | level badges | Pass (run for Error, read for the rest): Fatal looks like Error, where WPF made it lighter and bold | e2e "the grid shows the same columns..."; **OWNER**: accept that Fatal looks like Error |
| 5000 rows | every row in the DOM | virtualized | Pass (run): 17 rows in the DOM | e2e "Max takes 1 to 5000..." |
| Every app searched at once | `LogQueryService.SearchAsync` | the same | Pass (run) | e2e "every app is searched at once" |
| `issues` panel, `issuesTitle`, grouped with counts, hidden when none | `app.js` `renderIssues` | `Logs/Issues.tsx` | Pass (run): same groups and counts | e2e "errors are grouped into issues..." |
| Issue tooltip (first seen, sample message) | on the whole row | on the Issue cell | Pass (run) | e2e "errors are grouped into issues..." |
| Clicking an issue searches its sample message | `app.js` | `Issues.tsx` | Pass (run): for a multi-line message WPF finds 0 rows and Electron finds them | e2e "errors are grouped into issues..." |
| Clicking a row opens its JSON (`detailPane`, `detailContent`) | `app.js` `showDetail` | `Logs/Detail.tsx` | Pass (run): 480 px wide, beside the grid instead of over it | e2e "a clicked row opens its JSON..." |
| `btnCloseDetail` | `index.html` | `Detail.tsx` | Pass (run) | e2e "a clicked row opens its JSON..." |
| Escape closes the detail | none | `Detail.tsx` | Pass (run after the check, M.LOGS-T131): with the date picker open, the first Escape closes only the picker, the second the detail | e2e "Escape closes an open dropdown first..."; **OWNER**: the same with the calendar open |
| A store that cannot be read | no rows, no error | `Logs/Failures.tsx` names it and why, beside the readable stores' rows | Pass (run, M.LOGS-T136): better than WPF, which still shows nothing | e2e "each is named with the reason...", e2e "an unreadable store alone...", e2e "an empty store is no failure..." |

## Build, release and switch (M.LOGS-T111, T114, T116)

| Item | Old source | Electron counterpart | Result | Checked by |
|---|---|---|---|---|
| `R:\Apps\MindAttic.Log\` holds the WPF exe, the UiHost and the Electron exe | `run.ps1` | `.agent/publish.json` `kind: electron` | Pass (run): all three present, the WPF Reader starts | e2e "the services need neither WPF nor WebView2..." (the plan only); **OWNER**: after a deploy, all three are in the folder and start |
| `run.ps1` Run starts the Electron app | `run.ps1` | override `Exe` | Pass (read) | e2e "the services need neither WPF nor WebView2..." (the setting only); **OWNER**: `run.ps1`, Run Release opens the Electron app |
| Parity recorded | (new) | this file | Done, with the failures above | this file |
| Electron is the default, the WPF Reader stays installed | (new) | M.LOGS-T117 | Open, not part of this check | **OWNER**: M.LOGS-T117 |
