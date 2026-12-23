---
layer: reference
status: living
ticket: M.LOGS-T135
---
# MindAttic.Log Reader: UiHost contract

Every method `MindAttic.Log.Reader.UiHost` answers, with the state it publishes. The source of truth for the app's
own methods is `src/MindAttic.Log.Reader.Electron/contract.ts` (the C# in `src/MindAttic.Log.Reader.UiHost/Contract`
is generated from it); update this page with it. The wire protocol (envelope, hello, state, resume, shutdown, close
codes) is the kit's: `MindAttic.Components/docs/electron/PROTOCOL.md`.

## Connecting

JSON-RPC 2.0 over a WebSocket on `127.0.0.1`. The host writes `uihost.json` (port, path, pid, token hash; path
`/bridge`) and `uihost.token` (the token itself) under `%LOCALAPPDATA%\MindAttic\MindAttic.Log.Reader\`. The first
frame is `session.hello` with that token. In the Electron app, Main adds the token; the renderer never sees it.

## App methods

| Method | Params | Result |
|---|---|---|
| `logreader.apps.list` | `{}` | `{ sources: Source[], failures: Failure[] }` |
| `logreader.app.select` | `{ key }` | `{}` |
| `logreader.logs.query` | `{ sourceKey, filter }` | `{ entries: Entry[], issues: Issue[], failures: Failure[] }` |

### `logreader.apps.list`

Every app in every log store. When there is any, the first is "(every app)", key `*`.

`Source`: `{ key, store, appId, label }`. `key` is what the other methods take. `label` says where the logs live,
without credentials (for a SQLite store, the database file's path). A connection string is never sent.

`Failure`: `{ source, label, message }`: a store that could not be read, where it lives (never a connection string) and
why. Here `failures` holds the stores whose apps could not be listed (`source` is the kind of store, `sqlite` or
`sqlserver`): a SQL Server database that is unreachable or badly configured, or a Logging folder that cannot be listed.

### `logreader.app.select`

Saves `key` as the app shown at start (`LastAppId`) and publishes `logreader.settings` again. The key is not checked.

### `logreader.logs.query`

Call `logreader.apps.list` first: the host resolves `sourceKey` against the last list it gave. `*` searches every
source in that list (none before the first list), each for at most `SearchSecondsPerApp` seconds (setting, default 5),
keeping the newest matches it read.

`filter` is required; all of its fields are optional:

| Field | Type | Keeps |
|---|---|---|
| `sinceUtc`, `untilUtc` | ISO 8601 string or null | entries in that time range |
| `minLevel` | level or null | entries at this level or above |
| `application` | string or null | entries of this application |
| `category` | string or null | categories containing it |
| `searchText` | string or null | messages containing it |
| `maxResults` | integer | the number of rows to load (500 when left out) |

A level is 0 Verbose, 1 Debug, 2 Information, 3 Warning, 4 Error, 5 Fatal.

`Entry`: `{ id, timestampUtc, level, application, category, message, messageTemplate, exception, propertiesJson,
correlationId, machineName }`; `category`, `messageTemplate`, `exception`, `propertiesJson`, `correlationId` and
`machineName` can be null.

`Issue`: `{ shape, level, count, applications, firstSeenUtc, lastSeenUtc, sampleMessage }`. The returned Error and
Fatal entries grouped by shape (message template, or message, plus the exception's first line), most frequent first.

Errors: an unknown `sourceKey` or an unreadable time is `-32602` (invalid params). A store that cannot be read
(missing, locked, damaged, unreachable, or not a MindAttic.Log database) does not fail the call: `failures` names it
(`source` is its key), beside the entries of every store that could be read. A damaged store can have both a failure and
the entries read before it failed. A readable store with no matching entries has no failure, and neither has a search
that `SearchSecondsPerApp` cut short.

## State

| Path | Value | Published |
|---|---|---|
| `logreader.settings` | `{ lastAppId }` (a source key, or null) | at start and after each `logreader.app.select` |

The app sends no events of its own.

## Kit methods

Answered by `MindAttic.Components.Electron.Host` in every UiHost; parameters and results are in PROTOCOL.md.

| Method | Does |
|---|---|
| `session.hello` | authenticates the connection and agrees the protocol version and capabilities |
| `state.subscribe`, `state.unsubscribe` | starts or stops pushes (`state.snapshot`, `state.patch`) for state paths |
| `state.resume` | catches up after a reconnect |
| `host.info` | app name, versions, pid and epoch |
| `host.shutdown` | stops the host |
| `$/cancel` (notification) | cancels a call in flight |
