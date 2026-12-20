---
codex: 1
project: MindAttic.Log
code: M.LOGS
layer: stories
status: living
updated: 2026-10-14
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# MindAttic.Log — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test that proves it.
> "Consumer" = a MindAttic app taking a dependency on the `MindAttic.Log` package.
> Verified 2026-10-14: `dotnet test MindAttic.Log.slnx` → Failed: 0, Passed: 12, Total: 12 (exit 0),
> following the 2026-10-14 single-tier rewrite (docs/BIBLE.md §1.1). Epics B and D's older
> entries (`AddMindAtticLog_Makes_ILogger_Of_T_Resolvable` aside) describe the superseded/retired
> rolled-file and SQL-Server-write tiers and are kept as historical record, not current behavior.
> Each already-migrated consumer app (Automata, Ideas, Prose, Tutor, …) needs its own Phase-2 pass
> (docs/MIGRATION.md) onto the new standalone database before its own entries here are current
> again.

## Epic A — The shared schema

- **M.LOGS-US-A1 ✅** As a consumer, the SQLite tier's `CREATE TABLE` statement defines exactly the
  columns `LogSchema.Columns` declares, so the schema can't drift between the constant list and
  the DDL that actually runs. *(verified by `Columns_Cover_Every_Column_In_Sqlite_Ddl`.)*
- **M.LOGS-US-A2 ✅** As a consumer, both the SQL Server and SQLite DDL target the same table name
  (`MindAttic_Log`), so a query written for one backend needs only its table prefix changed to run
  on the other. *(verified by `Sqlite_And_SqlServer_Ddl_Reference_Same_Table`.)*
- **M.LOGS-US-A3 ✅** As a consumer, writing a log event through `MindAtticSqliteSink` produces a row
  with the level, application, rendered message, raw message template, and structured properties
  all readable back via plain SQL — proving the sink and the schema agree with each other, not
  just with themselves. *(verified by `Emit_Then_Dispose_Flushes_A_Readable_Row`.)*
- **M.LOGS-US-A4 ✅** As a consumer with no existing database file, constructing the sink creates one
  with the table already in it, so there's no separate migration step for the no-database tier.
  *(verified by `Constructor_Creates_Table_Even_With_No_Events_Emitted`.)*

## Epic B — Standalone database & row-based retention
> **Superseded 2026-10-14** (see docs/BIBLE.md §1.1): this epic used to be "the no-database
> (rolled SQLite) tier" — B1/B2/B3 below described `LogFileRoller`'s monthly-file rolling and
> file-count retention, which no longer exist now that every app (not just the no-database ones)
> gets one standalone, never-rolled `MindAttic.Log.db`. Rewritten in place rather than left to rot,
> since the underlying feature is gone, not renamed.

- **M.LOGS-US-B1 ✅** As a consumer, every app's database is one standalone, Vault-located
  `MindAttic.Log.db` — never rolled, never shared with the app's own store — resolved via
  `VaultPaths.LoggingDbPath(appId)` and passed in as `MindAtticLogOptions.DbPath`. *(verified by
  `AddMindAtticLog_Makes_ILogger_Of_T_Resolvable`, Vault's own `LoggingDbPath_Combines_Roaming_Root_Bucket_App_And_FileName`.)*
- **M.LOGS-US-B2 ✅** As a consumer, a background sweep deletes rows older than `RetainedDays` and
  reclaims the freed space, so disk usage stays bounded without ever rolling or replacing the file.
  *(verified by `PruneOldRows_Deletes_Rows_Older_Than_RetainedDays_But_Keeps_Newer_Ones`.)*
- **M.LOGS-US-B3 ✅** As a consumer migrating off the retired SQL Server/app-owned-SQLite tiers,
  `MindAtticLogMigrator` copies that app's historical rows into its new standalone database
  idempotently (a re-run after a partial failure doesn't duplicate rows) and only drops the source
  table when explicitly told to. *(verified by `MigrateFromSqliteAsync_Copies_All_Rows_Into_Destination`,
  `MigrateFromSqliteAsync_Rerun_Does_Not_Duplicate_Already_Copied_Rows`,
  `MigrateFromSqliteAsync_With_DropSource_Removes_The_Source_Table`,
  `MigrateFromSqliteAsync_Without_DropSource_Leaves_The_Source_Table_Intact`; the SQL Server source
  path against a real throwaway LocalDB database by
  `MigrateFromSqlServerAsync_Copies_Rows_Into_Destination_And_Drops_Source_When_Asked`,
  `[Explicit]` same convention as this ecosystem's other live-SQL-Server tests.)* That LocalDB run
  caught a real bug: an untyped `DateTime` watermark parameter was inferred as the legacy SQL
  `datetime` type (range 1753–9999) instead of the column's own `datetime2`, so
  `DateTime.MinValue` (the no-prior-migration watermark) overflowed the *parameter* on the very
  first run — fixed by pinning `SqlDbType.DateTime2` explicitly.

## Epic C — DI integration

- **M.LOGS-US-C1 ✅** As a consumer, `services.AddMindAtticLog(o => ...)` wires a Serilog pipeline
  under `ILogger<T>` with no call-site changes, and `ILogger<T>` actually resolves from the
  container. *(verified by `AddMindAtticLog_Makes_ILogger_Of_T_Resolvable`.)* An earlier version
  called `services.AddSerilog(...)` directly, which registers the Serilog bridge but not the open
  generic `ILogger<T>`/`ILoggerFactory` services — caught by Automata's own integration test before
  this story was marked done; fixed by routing through `services.AddLogging(builder => ...)`
  instead. See M.LOGS-US-C2.
- **M.LOGS-US-C2 ✅** As the first real consumer (Automata — see docs/MIGRATION.md), wiring
  `AddMindAtticLog` into `AddAutomataCore` with `Destination = LogDestination.Sqlite` pointed at
  Automata's own `automata.db` produces a working `MindAttic_Log` table inside that same file,
  coexisting with EF's own tables, reachable through the `ILogger<T>` calls `CollectionStore` /
  `WorkflowEngine` / etc. already make. *(verified by Automata repo's
  `MindAtticLogIntegrationTests.AddMindAtticLog_Writes_Into_The_Same_File_As_Automata_Own_Tables`;
  full Automata suite — 571/571 — still green after the change.)*
- **M.LOGS-US-C3 ✅** As a consumer with a non-`ILogger<T>` logging call-site pattern (Tutor's own
  static `Log`/`LogStore` facade), the sink can still be driven directly — not every app needs to
  go through `AddMindAtticLog`/DI at all. *(verified by Tutor repo's `MindAtticLogBridgeTests`:
  `Log_Error_Reaches_The_Shared_MindAttic_Log_Table` and
  `Existing_LogStore_Still_Receives_Entries_Alongside_The_Bridge`; full Tutor suite — 456/456 —
  still green after the change.)*

## Epic D — The SQL Server tier
> **Superseded 2026-10-14** (see docs/BIBLE.md §1.1): `LogDestination.SqlServer`/
> `WriteToMindAtticLog(LogDestination.SqlServer)`/`MindAtticLogEnricher` are deleted — the library
> no longer writes to SQL Server at all. D1 below is kept as the historical record of what shipped
> and was verified at the time; SQL Server now appears only as a one-shot *read* source for
> `MindAtticLogMigrator` (Epic B, M.LOGS-US-B3), never an ongoing write tier.

- **M.LOGS-US-D1 ✅ (retired)** As a consumer with SQL Server, `WriteToMindAtticLog(LogDestination.SqlServer)`
  configures `Serilog.Sinks.MSSqlServer` with `AutoCreateSqlTable = false` and additional columns
  mapped onto `LogSchema`'s names, and a row written through `ILogger<T>` actually lands and reads
  back correctly. *(verified by Ideas repo's `MindAtticLogSqlServerTests` —
  `AddMindAtticLog_SqlServer_Writes_A_Readable_Row_Through_ILogger` — against a throwaway SQL
  Server LocalDB database the test provisions and drops itself; `[Explicit]`, same convention as
  that repo's other live-SQL-Server tests.)* This run caught a real bug:
  `Level.StoreAsEnum` defaulted to `false` (stores the level as text, e.g. "Warning"), which doesn't
  fit `LogSchema`'s `TINYINT` column — fixed to `true` (Serilog's `LogEventLevel` is numbered
  identically to `Models.LogSeverity`, so both backends now store the same integer).

## Epic F — Ecosystem-wide pass

- **M.LOGS-US-F1 🟡** As a consumer with no test project of its own (Mobile, Formicarium,
  MindAttic.Vault.Dashboard), the pipeline can still be verified without inventing test
  infrastructure uninvited: run the real built app and confirm actual rows land. Mobile: ran the
  built exe, confirmed log lines reached the rolled `.db` file. Formicarium: ran the Dashboard
  against its dev LocalDB, confirmed 20 real rows in `dbo.MindAttic_Log`. Vault.Dashboard: ran the
  built app for 8 seconds, confirmed 61 real rows in the rolled file, including the background
  monitor's own startup line. Verified live, not by a named automated test — no test token to
  cite, honestly partial by this file's own convention (see docs/MIGRATION.md for the full account).
- **M.LOGS-US-F2 ✅** As a consumer with zero prior crash visibility (MediaButler's WPF front door had
  no `DispatcherUnhandledException`/`AppDomain.UnhandledException` handlers at all before this),
  the rolled-file tier can back a purpose-built crash log wired into newly-added handlers, not just
  an existing logging call site. *(verified by MediaButler repo's `CrashLogTests`; full suite
  298/298 still green.)*
- **M.LOGS-US-F3 ✅** As the library's own design, a narrowly-scoped domain-specific record table
  (MindAttic.Authentication's `AuthAuditLog`; MediaButler's NDJSON file-mutation `AuditLog`) is
  correctly never folded into `MindAttic_Log` — confirmed independently by two separate migrations
  reaching the same conclusion for different reasons, not just asserted once. See M.LOGS-LAW-1.
- **M.LOGS-US-F4 🟡** As the library's own design, an app with no real integration point (a stateless
  library, a pure-TUI tool whose "logging" is actually its interactive UI, a non-.NET script, an
  archived repo) is correctly left untouched rather than having a sink forced onto it. Confirmed
  across ten repos in a single ecosystem-wide pass (MindAttic.Deploy, Export, Helpers, Bob,
  Cryptography, Ideas.Library, Media, Psst, Web, ChiMesh) — see docs/MIGRATION.md for each one's
  specific reasoning. No test token: this story is a design judgment confirmed by absence of
  unnecessary code, not something an automated test asserts.

## Epic G — High-stakes and no-DI-container consumers

- **M.LOGS-US-G1 ✅ (historical — Phase-1 only)** As the reference app itself (Prose, a live production system with a 14-day
  Serilog file pipeline and `LogIssue` triage already relied on), the shared pipeline can be
  adopted additively — a second `builder.Logging.AddSerilog(...)` provider alongside the existing
  ones, writing `MindAttic_Log` into the same database, with nothing existing touched, rerouted,
  or removed. *(verified by Prose repo's `MindAtticLogSqlServerTests` —
  `AddMindAtticLog_SqlServer_Writes_A_Readable_Row_Through_ILogger` — against a throwaway LocalDB
  database; full suite 3007/3026 unchanged before/after. The live Hub process was subsequently
  redeployed and restarted — with explicit confirmation requested and given first — via its own
  official mechanism; a direct query against the real `Prose` database confirmed genuine startup
  diagnostics landing within seconds of the restart.)* The SQL Server write path this depended on is
  retired (see Epic D); Prose needs its own Phase-2 pass (docs/MIGRATION.md) onto a standalone
  `MindAttic.Log.db`, via `MindAtticLogMigrator`, before this story is current again.
- **M.LOGS-US-G2 🟡** As a consumer with no DI container at all (MindAttic.Launcher — Spectre.Console.Cli
  constructs commands directly, no `IServiceCollection`), the pipeline can still be wired by
  calling `WriteToMindAtticLog` directly on a `LoggerConfiguration` at the entry point, with a
  top-level try/catch giving the app its first crash visibility ever. Verified live: ran the built
  exe, confirmed the rolled file and its table are created cleanly — no automated test, no token
  to cite, honestly partial (same live-verification class as M.LOGS-US-F1).

## Epic E — MindAttic.Log.Reader

- **M.LOGS-US-E1 🟡** As an operator, I can open a folder of rolled `MindAttic.Log.*.db` files, filter
  by date/level/application/category/text, and see matching rows. The WPF+WebView2 shell and
  `LogQueryService` build clean (`dotnet build MindAttic.Log.Reader`); not yet manually verified
  against a real log file in a running window (no interactive Windows session available at the
  time this was written).
- **M.LOGS-US-E2 ⬜** As an operator, I can connect to a SQL Server `MindAttic_Log` table the same way.
  Query path exists (`LogQueryService.QuerySqlServerAsync`); unverified end to end.
- **M.LOGS-US-E3 ⬜** As an operator, SQL Server connection strings resolve through MindAttic.Vault by
  name rather than being typed in plaintext (`M.LOGS-LAW-2`). Not yet built — v1's `sqlServerInput`
  box takes a raw string for the session only.

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| M.LOGS-T1 | 2026-10-12 | docs | closed | Start the permanent ticket log in USER_STORIES.md | — |
| M.LOGS-T2 | 2026-10-14 | chore | closed | NUnit tests for Reader LogQueryService.QueryAsync filtering (MindAttic.Log.Reader/Services/LogQueryService.cs, LogFilter.cs): seed a temp MindAttic.Log.db via MindAtticSqliteSink or LogSchema DDL and assert SinceUtc/UntilUtc bounds are inclusive, MinLevel keeps Level at or above, Application is exact match, Category and SearchText are case-insensitive substring LIKE matches, filters combine with AND, empty filter returns everything, results are newest-first and capped at MaxResults; also LogFilter JSON from app.js (web camelCase, MaxResults accepted as a string, default 500). The Reader has no test coverage at all and this is the viewer's whole query surface. | c34ec76 |
| M.LOGS-T3 | 2026-10-14 | chore | closed | NUnit tests for Reader LogQueryService robustness and row mapping: QueryAsync returns empty for a missing file and for a non-SQLite or table-less file instead of throwing, opens read-only (no file created, no writes) and can read while a MindAtticSqliteSink holds the db open in WAL mode, ReadEntry round-trips every column (nullable Category/MessageTemplate/Exception/PropertiesJson/CorrelationId/MachineName as null, TimestampUtc parsed as UTC Kind regardless of current culture); plus DiscoverApps lists only app folders containing MindAttic.Log.db, ordered case-insensitively, and returns empty when the Logging bucket is absent (redirect APPDATA or VaultPaths root for the test). | b33671b |
| M.LOGS-T4 | 2026-10-14 | chore | wont-do | NUnit tests for MindAtticSqliteSink column mapping (MindAttic.Log/Sinks/MindAtticSqliteSink.cs): SourceContext property lands in Category and CorrelationId property in CorrelationId, both excluded from PropertiesJson, PropertiesJson is NULL when no other properties exist, Exception column holds exception ToString and NULL otherwise, MachineName is set, TimestampUtc is ISO-8601 UTC (round-trip o format) even for non-UTC offsets, and all six Serilog levels map to the matching LogSeverity ints. Only the happy path with one Warning row is covered today. | portfolio reset: audit nice-to-have; column mapping already exercised by Reader round-trip tests |
| M.LOGS-T5 | 2026-10-14 | chore | closed | NUnit tests for MindAtticSqliteSink batching and M.LOGS-LAW-3 resilience: reaching batchSize flushes without Dispose, the flush timer flushes with a short flushInterval, multiple events in one batch all persist, Emit/Flush/Dispose never throw when the db becomes unwritable (file locked, deleted, or read-only), PruneOldRows swallows errors, retainedDays of 0 or negative disables the retention timer and keeps old rows, constructor creates a missing parent directory and puts the db in WAL journal mode. A sink exception would crash the host app, so this contract needs guarding. | be9a341baed917be0066603ddb3cb992ed21e15b |
| M.LOGS-T6 | 2026-10-14 | chore | closed | NUnit tests for LoggerConfigurationExtensions.WriteToMindAtticLog and AddMindAtticLog validation and levels (MindAttic.Log/Extensions): WriteToMindAtticLog throws InvalidOperationException for null or blank DbPath, AddMindAtticLog throws for blank Application, MinimumLevel is honored end to end (events below it are not written, events at or above are, via ILogger of T then disposing the provider to flush), Application option lands in the Application column, and RetainedDays is passed through to the sink. Current tests only check ILogger of T resolves. | 7ec6b1fbc4d4486c0b20085faf1c7ebfe2ddeb41 |
| M.LOGS-T7 | 2026-10-14 | chore | wont-do | NUnit tests for MindAtticLogMigrator.MigrateFromSqliteAsync watermark and fidelity gaps (MindAttic.Log/Migration/MindAtticLogMigrator.cs): watermark is scoped per Application so a destination already holding another app's newer rows still copies this app's rows, a rerun after new source rows were added copies only rows newer than the destination max timestamp, all nullable columns (Category, MessageTemplate, Exception, PropertiesJson, CorrelationId, MachineName) survive the copy as values or NULL, and destination parent directory is created when missing. | portfolio reset: one-shot SQLite migrator edge cases; Phase-2 migration done |
| M.LOGS-T8 | 2026-10-14 | docs | closed | MIGRATION.md is missing IdiotProof, JobHunt, TaxRateCollector and the Prose.Mcp/Tutor.Mcp processes; list every app with its logging status | 5411659 |
| M.LOGS-T9 | 2026-10-16 | chore | closed | Bug hunt: run an exhaustive /bughunt over the whole repo and fix every real bug found (each fix under its own fix ticket), then hunt again; close this only when a full pass finds nothing | 95a79269052f42013b5f246f39134810cc567144 |
| M.LOGS-T10 | 2026-10-16 | chore | wont-do | Run the full unit test suite and fix every failure (each under its own fix ticket) until it passes; put the passing run in --ref. No test project: close this wont-do saying so | portfolio reset: repo-sweep test loop; tests run only on explicit owner request |
| M.LOGS-T11 | 2026-10-16 | chore | wont-do | Clean up code and docs: remove dead code, stale comments and outdated or duplicated docs, and simplify where behaviour doesn't change (/simplify); tests stay green | portfolio reset: generic cleanup, audit nice-to-have |
| M.LOGS-T12 | 2026-10-16 | docs | closed | Bring README.md up to date with the code as it is now (what it is, setup, usage, commands, current state), following codex-standard/README-STYLE.md; README.htm regenerated if the repo has one | already done: README.md current (SQL Server store, store selection, migrator: 25869dc) |
| M.LOGS-T13 | 2026-10-16 | docs | closed | Update USER_STORIES.md | — |
| M.LOGS-T14 | 2026-10-19 | chore | wont-do | Convert tracked source files to LF line endings via .gitattributes, per HOUSE-LAW-13 (low priority) | — |
| M.LOGS-T15 | 2026-10-20 | docs | closed | Publish MindAttic.Log docs to GitHub Pages via the shared Agency DocFX pipeline: run adopt-docs-site.ps1 (README.md as home page, docs/*.md as articles, API reference only where the code builds in CI), enable Pages with build_type=workflow, set the repo homepage URL, retire tools/build-readme.ps1 and README.htm, confirm the docs Actions run is green and https://mindattic.github.io/MindAttic.Log/ returns 200. Depends on MAT-T8. | — |
| M.LOGS-T16 | 2026-10-22 | docs | closed | Update USER_STORIES.md | — |
| M.LOGS-T17 | 2026-10-22 | feature | closed | Log stores are pluggable and discoverable (owner 2026-10-22): today every app writes only its standalone SQLite MindAttic.Log.db (MindAtticSqliteSink, LoggerConfigurationExtensions) and the Reader (LogQueryService, LogSource) only finds those files under %APPDATA%\MindAttic\Logging\<appId>. Add a log-store abstraction with a SQL Server store (a dedicated MindAttic.Log database on the full instance beside Prose, MSSQLSERVER/localhost, for corporate-grade apps) beside the SQLite one, chosen per app by configuration (a connection string, or the SQLite default for small apps and games), with room for other store types later (a provider registry, not a hard-coded switch); the Reader discovers every app's logs wherever they are (each SQLite file and each configured server database) through the same abstraction and queries them alike; keep SQLite fully working and a migrator from an app's SQLite file to SQL Server | children done |
| M.LOGS-T18 | 2026-10-23 | docs | closed | many billions of tokens | — |
| M.LOGS-T19 | 2026-10-24 | docs | closed | Update USER_STORIES.md | — |
| M.LOGS-T20 | 2026-10-31 | feature | closed | LAMP: move MindAttic.Log Reader's app-level settings and keys to MindAttic.Vault.Desktop (manifest, LoadOrSeed, shared named keys, cog opens Vault) | 2ac9862 LampReaderSettingsTests (46/46) |
| M.LOGS-T21 | 2026-10-31 | chore | closed | Vault tab named after the repo: 'Log Reader' -> 'MindAttic.Log' | M.VALT-T78 4c63e13 |
| M.LOGS-T22 | 2026-10-31 | docs | closed | Update USER_STORIES.md | — |
| M.LOGS-T23 | 2026-11-02 | docs | closed | Adopt MindAttic.Agency docs-site pipeline, publish README to GitHub Pages (HOUSE-LAW-14) | — |
| M.LOGS-T24 | 2026-11-02 | fix | closed | Bughunt sweep, two passes: find and fix real bugs across tracked source (user request 2026-11-02) | — |
| M.LOGS-T25 | 2026-11-02 | fix | closed | Fix the open item the 2026-11-02 bughunt left for decision (Debug/Verbose reach the Serilog sink) | — |
| M.LOGS-T26 | 2026-11-10 | chore | closed | Crash recovery: commit the command-catalog sync (.agent/commands/*.md) and regenerated docs/USER_STORIES.md left uncommitted by the session crash | — |
| M.LOGS-T27 | 2026-11-10 | chore | closed | Adopt the shared docs-site pipeline: turn on GitHub Pages | — |
| M.LOGS-T28 | 2026-11-17 | docs | closed | Update USER_STORIES.md | — |
| M.LOGS-T29 | 2026-11-22 | feature | closed | Add ILogStore/provider registry abstraction in MindAttic.Log and move the existing SQLite sink (MindAtticSqliteSink, LoggerConfigurationExtensions) behind it, SQLite staying the default | bf5054b |
| M.LOGS-T30 | 2026-11-22 | feature | closed | Add a SQL Server log store (dedicated MindAttic.Log database on localhost/MSSQLSERVER) chosen per app by a connection string in configuration | 2a016bd |
| M.LOGS-T31 | 2026-11-22 | feature | closed | Make the Reader (LogQueryService, LogSource) discover and query every app's logs through the store abstraction, across SQLite files and configured SQL Server databases | 5a9a126714ba5f63f03eec8e1af6c8db85d30c8d |
| M.LOGS-T32 | 2026-11-22 | feature | closed | Add a migrator that copies an app's SQLite MindAttic.Log.db into the SQL Server store | 25869dc |
| M.LOGS-T33 | 2026-11-22 | docs | closed | 2026-11-22 morning | — |
| M.LOGS-T34 | 2026-11-24 | fix | wont-do | Hunt the whole repo for real bugs with no time limit and fix every confirmed one | portfolio reset: open-ended bughunt with no concrete defect |
| M.LOGS-T35 | 2026-11-24 | chore | closed | MindAttic.Log docs/MIGRATION.md lists MindAttic.Storage instead of MindAttic.Media | children done |
| M.LOGS-T36 | 2026-11-24 | docs | closed | docs/MIGRATION.md (~line 69): the MindAttic.Media row becomes MindAttic.Storage (library + Azure variant) | d93f8f7 |
| M.LOGS-T37 | 2026-11-26 | fix | closed | Reader category and search filters treat % and _ typed by the user as LIKE wildcards; escape them so the match is a literal substring | 95a79269052f42013b5f246f39134810cc567144 |
| M.LOGS-T38 | 2026-11-27 | feature | closed | Logging can never take the host app down, and misconfiguration fails fast at startup | children done |
| M.LOGS-T39 | 2026-11-27 | feature | closed | Batching, flush timer, retention and never-throw behaviour of MindAtticSqliteSink are tested | 9b35ca7 be9a341 |
| M.LOGS-T40 | 2026-11-27 | feature | closed | WriteToMindAtticLog and AddMindAtticLog reject bad options and honour MinimumLevel end to end | children done |
| M.LOGS-T41 | 2026-11-27 | feature | closed | Apps can log to one shared SQL Server store, shipped as MindAttic.Log 4.0 with docs that name every store and consumer | children done |
| M.LOGS-T42 | 2026-11-27 | feature | closed | MindAttic.Log 4.0.0 on C:\LocalNuGet carries the SQL Server store | children done |
| M.LOGS-T43 | 2026-11-27 | chore | closed | Bump MindAttic.Log to 4.0.0 (the SQL Server store, ILogStore registry and SQLite-to-SQL-Server migrator landed after 3.0.0 was packed: M.LOGS-T29..T32) and pack it with its snupkg to C:\LocalNuGet; docs/overview.md names the version | 16a4ce9121f5268037eed8ccfdec1e0178897f0b |
| M.LOGS-T44 | 2026-11-27 | feature | closed | The docs describe every shipped store and every consuming app | children done |
| M.LOGS-T45 | 2026-11-27 | docs | closed | docs/BIBLE.md: describe the ILogStore/LogStoreRegistry seam, the optional shared SQL Server MindAttic.Log database (MindAtticSqlServerSink, selected by ConnectionString or Store), the Reader per-store readers and MigrateSqliteToSqlServerAsync, and adjust the one-backend promise and verified state to match | b39831b78eefbfa6b7a5ae22f12b1a82b74fb308 |
| M.LOGS-T46 | 2026-11-27 | feature | wont-do | MS-50 check #2 (exists) fails: MindAttic.Log.4.0.0.nupkg in C:\LocalNuGet | portfolio reset: covered by the milestone's own tasks; the check passes when they are done (steward does not re-propose a declined check ticket) |
| M.LOGS-T47 | 2026-11-29 | feature | closed | Replace the README-rendered GitHub Page with a marketing brochure (.github/brochure.json, shared Agency generator, MAT-T356) | 51f6f4a |
| M.LOGS-T48 | 2026-11-29 | chore | closed | README.md becomes the standard short pointer to the repo's MindAttic docs wiki page; its full content moves to docs/overview.md, the wiki front page (MAT-T355) | — |
| M.LOGS-T49 | 2026-11-30 | feature | closed | Built: Logging pipeline | built: see docs/SPEC.md |
| M.LOGS-T50 | 2026-11-30 | feature | closed | Apps log through ILogger<T> into one strict schema | built |
| M.LOGS-T51 | 2026-11-30 | feature | closed | As an app, I call AddMindAtticLog and keep logging through ILogger<T>; every row lands in the strict LogEntry/MindAttic_Log schema | built: MindAttic.Log/Extensions, Schema/LogSchema.cs |
| M.LOGS-T52 | 2026-11-30 | feature | closed | As an app, my logs go to my own MindAttic.Log.db under the Vault Logging root, in WAL mode so the Reader can read while I write | built: MindAtticSqliteSink.cs |
| M.LOGS-T53 | 2026-11-30 | feature | closed | As an app, rows older than RetainedDays are pruned on a timer; 0 or less keeps everything | built: MindAtticSqliteSink.PruneOldRows |
| M.LOGS-T54 | 2026-11-30 | feature | closed | One WPF reader browses every app's logs | built |
| M.LOGS-T55 | 2026-11-30 | feature | closed | As the owner, I deploy and run the Reader from R:\MindAttic\Apps\MindAttic.Log through the shared run menu | built: 5af4b5d |
| M.LOGS-T56 | 2026-11-30 | feature | closed | 3.0.0 on the local feed | built |
| M.LOGS-T57 | 2026-11-30 | feature | closed | As a consuming app, I reference MindAttic.Log 3.0.0 (with snupkg) from C:\LocalNuGet | built: C:\LocalNuGet\MindAttic.Log.3.0.0.nupkg |
| M.LOGS-T58 | 2026-11-30 | feature | open | Anyone can search every app's logs in one place and see repeated failures grouped as issues | — |
| M.LOGS-T59 | 2026-11-30 | feature | closed | Search across apps and group repeated errors into issues with counts and first and last seen | children done |
| M.LOGS-T60 | 2026-11-30 | feature | closed | As the owner, I want to search all apps' logs and see repeated errors as issues, so that I know what is breaking without reading raw lines | ede9f3a2d92eb2147559300f7b2d8a4ce583d7ec |
| M.LOGS-T61 | 2026-11-30 | feature | open | Docs current, 5.0 published, owner sign-off | — |
| M.LOGS-T62 | 2026-11-30 | feature | open | As the owner, I want Log 5.0 published with docs current, so that apps can drop their own log stores | — |
| M.LOGS-T63 | 2026-12-01 | feature | closed | The Reader picks an app and filters its rows by since and until, minimum level, application, category, message text and count, newest first, and shows every field of a clicked row | 4b76958 64d2596 |
| M.LOGS-T64 | 2026-12-01 | feature | closed | An app leaving the retired SQL Server, app-owned SQLite or rolled-file tiers copies its old MindAttic_Log rows into its standalone MindAttic.Log.db once, idempotent by watermark, with an opt-in dropSource | 64d2596 b07162f |
| M.LOGS-T65 | 2026-12-01 | chore | closed | Directory.Build.props, the solution, the test project, the LocalNuGet feed config and tools/codex.ps1 (doctor and digest) | c05731e |
| M.LOGS-T66 | 2026-12-01 | feature | closed | Built membrane of E1: MindAtticLogOptions is the one options bag the write path (F1.1) and the store registry (Log store abstraction) share, and the Reader's App composes Vault settings with the store readers (F1.2 with the stores) | 64d2596 |
| M.LOGS-T67 | 2026-12-01 | chore | closed | Abstract and rebuild the level mapping: ServiceCollectionExtensions.ToSerilogLevel (:62-71) copies LoggerConfigurationExtensions.MapLevel (:20-29), and LogEventFields.MapLevel (:10-19) is the reverse table; one mapping type owns both directions | 9b7fb2ed81fd63c3da8bd62975ed9e15c8f72e7a |
| M.LOGS-T68 | 2026-12-01 | chore | closed | Abstract and rebuild the sink batching: the queue, flush timer, retention timer and dispose of MindAtticSqliteSink (:28-32, :57-84, :171-176) are repeated in MindAtticSqlServerSink (:31-36, :48-60, :102-113, :189-194); one batching base serves both stores | 4028f74b3a8f4d2a20e5fc6d334f14bb27a90b58 |
| M.LOGS-T69 | 2026-12-01 | chore | closed | Abstract and rebuild MindAtticLogMigrator: the legacy copy into SQLite (:29-136, :317-421, M.LOGS-T64) and the SQLite-to-SQL-Server copy (:138-296, M.LOGS-T32) become two types, the SQL Server insert reuses the sink's statement (:264-284 against the sink's :123-139), and the class doc (:8-26) describes both | e09f4390e2e61b2e50f165d3b4af6be223845614 |
| M.LOGS-T70 | 2026-12-01 | chore | closed | Move the assembly-wide [SetUpFixture] TestVaultRoots (LampReaderSettingsTests.cs:9-30) into its own fixture file | 9adb064eb95ddd5baeb53667c98cd3f67db16d5b |
| M.LOGS-T71 | 2026-12-01 | chore | closed | Remove the unused Serilog.Sinks.File, Serilog.Formatting.Compact and Microsoft.Extensions.Options references from MindAttic.Log.csproj and correct its Description and SqlClient comment (SQLite only, no SQL Server) plus the tier wording in LogEntry.cs:4-7 and LogSchema.cs:20-24, before 4.0.0 is packed | a7bb8e838302c7755979a84a4cb73de8a47ecdd6 |
| M.LOGS-T72 | 2026-12-01 | fix | closed | SqliteLogStoreReader calls Directory.GetDirectories unguarded (SqliteLogStoreReader.cs:26), breaking ILogStoreReader's promise that a bad source is skipped, never thrown; the Reader then aborts ready before posting its settings | 6d4828facfe3f754b96b14c80d75c435e0ab2000 |
| M.LOGS-T73 | 2026-12-01 | fix | closed | SqlServerLogStoreReader puts the full connection string in LogSource.Path (SqlServerLogStoreReader.cs:38), which the Reader sends to the WebView in onApps and app.js shows when no label is set, so a SQL-auth password reaches the page | fc5a72303ecab53bea0810c0bbf790fab0b24566 |
| M.LOGS-T74 | 2026-12-01 | feature | closed | Membrane of E2: the sink's resilience (F2.1, M.LOGS-T5) and registration validation (F2.2, M.LOGS-T6) meet in one host: a misconfigured registration fails fast with a clear error, while a valid registration whose database later turns unwritable keeps the host running | 4028f74 |
| M.LOGS-T75 | 2026-12-01 | feature | closed | Membrane of E3: the 4.0.0 package (F3.1) and the docs naming every store (F3.2) meet in a consumer: an app restored from C:\LocalNuGet alone logs to the shared SQL Server store as the BIBLE and MIGRATION.md say, and the Reader lists it | 16a4ce9 |
| M.LOGS-T76 | 2026-12-01 | feature | closed | Membrane of F3.2: MIGRATION.md's app list (M.LOGS-T8) and the BIBLE's store description (M.LOGS-T45) agree: every app MIGRATION.md lists names a store the BIBLE describes, and every code span names real source | b39831b78eefbfa6b7a5ae22f12b1a82b74fb308 |
| M.LOGS-T77 | 2026-12-01 | feature | closed | Membrane of E4: search and issue grouping (F4.1) proven across apps and stores before release: one query over the shared store returns every app's matching lines and groups an error repeated in two apps as one issue with its count; the 5.0 release (F4.2) requires this membrane (R51) | ede9f3a |
| M.LOGS-T78 | 2026-12-01 | fix | closed | MindAtticSqliteSink's constructor does file I/O outside any try, so an unwritable DbPath fails host startup against LAW-3; defer the schema to the first flush as the SQL Server sink does | 9b35ca76662a63b12d6eaaf3ee225340a73bd7a6 |
| M.LOGS-T79 | 2026-12-01 | fix | closed | BatchedLogSink.Dispose does not wait for a flush the timer already started, so a batch in flight when the host exits is lost (found by M.PSST-T17's run) | df10012214b8842cf7af5ba5726f84346d8b579f |
| M.LOGS-T80 | 2026-12-03 | chore | closed | Commit the regenerated docs/USER_STORIES.md before the workspace reset (MAT-T541) | 6296871 |
| M.LOGS-T81 | 2026-12-03 | chore | open | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | — |
| M.LOGS-T82 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.LOGS-T83 | 2026-12-03 | fix | closed | Use the Release folder: one flat Release deploy, no C:\Apps or Debug/Release paths (MAT-T550) | 3486e23 |
| M.LOGS-T84 | 2026-12-03 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.LOGS-T85 | 2026-12-07 | feature | open | MindAttic.Log gets MindAttic.Log.Reader.Electron.exe, an Electron + React log viewer over a headless MindAttic.Log.Reader.UiHost, at parity or better with MindAttic.Log.Reader (WPF + WebView2), which stays installed beside it | — |
| M.LOGS-T86 | 2026-12-07 | feature | open | The Reader's query services live in MindAttic.Log.Reader.Core and MindAttic.Log.Reader.UiHost serves them over the kit's Electron.Host with a documented contract | — |
| M.LOGS-T87 | 2026-12-07 | feature | wont-do | The Reader's services live in a net10.0 library the WPF Reader and the UiHost both reference | duplicate of M.LOGS-T90 |
| M.LOGS-T88 | 2026-12-07 | feature | wont-do | The Reader's services live in a net10.0 library the WPF Reader and the UiHost both reference | duplicate of M.LOGS-T90 |
| M.LOGS-T89 | 2026-12-07 | feature | wont-do | The Reader's services live in a net10.0 library the WPF Reader and the UiHost both reference | duplicate of M.LOGS-T90 |
| M.LOGS-T90 | 2026-12-07 | feature | closed | The Reader's services live in a net10.0 library the WPF Reader and the UiHost both reference | children done |
| M.LOGS-T91 | 2026-12-07 | feature | closed | Create MindAttic.Log.Reader.Core and move the Reader services into it | 75c8aa9 |
| M.LOGS-T92 | 2026-12-07 | feature | wont-do | MindAttic.Log.Reader.UiHost serves app discovery and queries over the kit's Bridge, never exposing a source path | duplicate of M.LOGS-T93 |
| M.LOGS-T93 | 2026-12-07 | feature | closed | MindAttic.Log.Reader.UiHost serves app discovery and queries over the kit's Bridge, never exposing a source path | children done |
| M.LOGS-T94 | 2026-12-07 | feature | closed | Create MindAttic.Log.Reader.UiHost with apps.list, app.select, settings.get and logs.query | 9c69256 |
| M.LOGS-T95 | 2026-12-07 | feature | closed | docs/SPEC.md names the Electron app's features and stories before code lands | a697d89 |
| M.LOGS-T96 | 2026-12-07 | docs | wont-do | Add the Electron app section to docs/SPEC.md | duplicate of M.LOGS-T99 |
| M.LOGS-T97 | 2026-12-07 | docs | wont-do | Add the Electron app section to docs/SPEC.md | duplicate of M.LOGS-T99 |
| M.LOGS-T98 | 2026-12-07 | docs | wont-do | Add the Electron app section to docs/SPEC.md | duplicate of M.LOGS-T99 |
| M.LOGS-T99 | 2026-12-07 | docs | closed | Add the Electron app section to docs/SPEC.md | a697d89 |
| M.LOGS-T100 | 2026-12-07 | docs | wont-do | Add the Electron app section to docs/SPEC.md | duplicate of M.LOGS-T99 |
| M.LOGS-T101 | 2026-12-07 | feature | open | MindAttic.Log.Reader.Electron exists on the kit, opens the standard shell, and starts or reuses the UiHost | — |
| M.LOGS-T102 | 2026-12-07 | feature | closed | MindAttic.Log.Reader.Electron opens the kit shell and connects to the UiHost | children done |
| M.LOGS-T103 | 2026-12-07 | feature | closed | Scaffold MindAttic.Log.Reader.Electron with the kit | 14d5648 |
| M.LOGS-T104 | 2026-12-07 | feature | closed | Electron main starts or reuses the Reader UiHost and the renderer lists apps | c030c0b |
| M.LOGS-T105 | 2026-12-07 | feature | open | The app picker, filters, results grid, issues panel and detail pane work in Electron at parity or better | — |
| M.LOGS-T106 | 2026-12-07 | feature | closed | The app picker and filter bar in Electron at parity | children done |
| M.LOGS-T107 | 2026-12-07 | feature | closed | Build the app picker and filter bar | 15af168 |
| M.LOGS-T108 | 2026-12-07 | feature | closed | The results grid, issues panel and detail pane in Electron at parity | children done |
| M.LOGS-T109 | 2026-12-07 | feature | closed | Build the results grid, issues panel and detail pane | ef7e6e9 |
| M.LOGS-T110 | 2026-12-07 | feature | open | run.ps1 builds the UiHost and the Electron app in Release and /release copies them to R:\Apps\MindAttic.Log\ beside MindAttic.Log.Reader.exe | — |
| M.LOGS-T111 | 2026-12-07 | feature | open | The Release build and deploy include MindAttic.Log.Reader.Electron.exe and the UiHost | — |
| M.LOGS-T112 | 2026-12-07 | chore | open | Build and deploy the Electron app and UiHost from run.ps1 | — |
| M.LOGS-T113 | 2026-12-07 | feature | open | A recorded parity check passes and the Electron app becomes the default Log Reader; the WPF Reader stays installed | — |
| M.LOGS-T114 | 2026-12-07 | feature | open | A parity check of every control and message of the Reader page is recorded | — |
| M.LOGS-T115 | 2026-12-07 | docs | open | Write the parity checklist and record the results | — |
| M.LOGS-T116 | 2026-12-07 | feature | open | After the parity record, the Electron app is the default Log Reader and the WPF Reader stays | — |
| M.LOGS-T117 | 2026-12-07 | chore | open | Make the Electron app the default entry and keep WPF | — |
| M.LOGS-T118 | 2026-12-19 | feature | closed | Every caller of MindAttic.Log's WPF app is listed in docs/ELECTRON-PORT.md as kept, repointed or shimmed, and src/MindAttic.Log.Reader.Electron/contract.ts with its generated C# declares every method and state path the WPF UI uses (MAT-T732, mindattic-agent-standard/docs/ELECTRON-STANDARD.md section 8 feature 1) | children done |
| M.LOGS-T119 | 2026-12-19 | docs | closed | MindAttic.Log: write docs/ELECTRON-PORT.md, the caller inventory for the Electron port (mindattic-agent-standard/docs/ELECTRON-STANDARD.md section 6): grep the workspace D:\Projects\MindAttic (plus R:\Apps shortcuts, Auto.GamePlay's TourGroup entries and MindAttic.Scheduler jobs) for the exe built from MindAttic.Log/MindAttic.Log.Reader (WPF frame around WebView2 wwwroot), its command-line switches, named pipes, mutexes, x:// protocol, app-bus source names and every x:Name/AutomationId a tour, test or doc names; list each with file:line and mark it kept (UiHost or kit keeps it), repointed (a proposed task filed in the caller's repo) or shimmed (MindAttic.Components.Electron.Shim). Also record each WPF window/view with its XAML line count and the MainWindow size/min size for createApp({ window }). Also list the postMessage calls (ready, selectApp, query, onApps, onSettings, onResults, onIssues, onError) between wwwroot and MainWindow.xaml.cs. Acceptance: docs-only commit; the repo still builds (dotnet build) | f28cf98 |
| M.LOGS-T120 | 2026-12-19 | feature | closed | MindAttic.Log: src/MindAttic.Log.Reader.Electron/contract.ts (defineContract) declares every call (<app>.<noun>.<verb>), state path (<app>.<noun>) and event the views of MindAttic.Log/MindAttic.Log.Reader (WPF frame around WebView2 wwwroot) use, read from its view models and code-behind, and the generated C# lands in src/MindAttic.Log.Reader.UiHost/Contract/; no method bodies yet (mindattic-agent-standard/docs/ELECTRON-STANDARD.md sections 2-3, feature 1). Acceptance: npm run typecheck in src/MindAttic.Log.Reader.Electron and dotnet build of the solution pass | 86c4e5f |
| M.LOGS-T121 | 2026-12-19 | feature | open | MindAttic.Log.Reader.Electron.exe takes the WPF app's argv and deep links, tray and shortcuts where it had them, media roots and --tour safe demo state (MAT-T732, mindattic-agent-standard/docs/ELECTRON-STANDARD.md sections 3, 5 and 8 feature 5) | — |
| M.LOGS-T122 | 2026-12-19 | feature | open | After the owner signs off the parity check (M.LOGS-T113), MindAttic.Log/MindAttic.Log.Reader (WPF frame around WebView2 wwwroot) with its tests, its MindAttic.Components.Wpf reference and App.xaml is deleted in one task and beside is removed from .agent/publish.json (MAT-T732 amends this epic's 'WPF stays installed'; mindattic-agent-standard/docs/ELECTRON-STANDARD.md section 1 rule 4) | — |
| M.LOGS-T123 | 2026-12-19 | feature | closed | Callers and contract works as one: wire its stories together and prove the feature's acceptance end to end | children done |
| M.LOGS-T124 | 2026-12-19 | feature | open | Headless reader and UiHost works as one: wire its stories together and prove the feature's acceptance end to end | — |
| M.LOGS-T125 | 2026-12-19 | feature | closed | LogsPage reads the logreader.settings state, apps.list and a logs.query of the first source, run once in the built Electron app to prove the contract and UiHost work as one | e72942a |
| M.LOGS-T126 | 2026-12-19 | feature | open | Log viewer page works as one: wire its stories together and prove the feature's acceptance end to end | — |
| M.LOGS-T127 | 2026-12-19 | fix | closed | Reader.Electron: logs.query on '*' with a Message filter got no answer within the bridge's 30000 ms (35 stores, 2026-12-20 run); the every-app search must answer inside the call timeout or the UiHost raise it | a95de32 |
| M.LOGS-T128 | 2026-12-19 | chore | closed | Where a non-epic ticket filed without a parent is seated and flagged, so none enters the plan unseated; move its children to where they really belong | children done |
| M.LOGS-T129 | 2026-12-19 | feature | open | Intake works as one: wire its features together and prove the epic's acceptance end to end | — |
