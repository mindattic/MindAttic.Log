# Code ledger: MindAttic.Log

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger MindAttic.Log`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 43 of 43 files (100%).** Unseated: 0. Unaccounted: 0.

## Assigned

| Path | Ticket | How | Note |
|---|---|---|---|
| `.github/` | M.LOGS-T65 | assigned | vendor: Agency brochure workflow (M.LOGS-T47 parented only in MAT-T356, R73) |
| `Directory.Build.props` | M.LOGS-T65 | assigned | build |
| `MindAttic.Log.Reader/App.xaml` | M.LOGS-T66 | assigned | built membrane: the Reader's composition |
| `MindAttic.Log.Reader/App.xaml.cs` | M.LOGS-T66 | assigned | built membrane: Vault settings with the store readers; credit to M.LOGS-T31 wrong |
| `MindAttic.Log.Reader/MainWindow.xaml` | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/MainWindow.xaml.cs` | M.LOGS-T54 | assigned | the WebView bridge: browse (M.LOGS-T63) and app choice (M.LOGS-T20), both under F1.2 |
| `MindAttic.Log.Reader/MindAttic.Log.Reader.csproj` | M.LOGS-T54 | assigned | build |
| `MindAttic.Log.Reader/Services/ILogStoreReader.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader/Services/LogFilter.cs` | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/Services/LogQueryService.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader/Services/LogRows.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader/Services/LogSource.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader/Services/ReaderSettings.cs` | M.LOGS-T20 | assigned | the Vault manifest is the story's subject; credit to M.LOGS-T31 wrong |
| `MindAttic.Log.Reader/Services/ReaderSettingsStore.cs` | M.LOGS-T20 | assigned | credit stood |
| `MindAttic.Log.Reader/Services/SqliteLogStoreReader.cs` | M.LOGS-T31 | assigned | credit stood; fix M.LOGS-T72 follows |
| `MindAttic.Log.Reader/Services/SqlServerLogStoreReader.cs` | M.LOGS-T31 | assigned | credit stood; fix M.LOGS-T73 follows |
| `MindAttic.Log.Reader/wwwroot/` | M.LOGS-T63 | assigned | the browse and filter page |
| `MindAttic.Log.slnx` | M.LOGS-T65 | assigned | build |
| `MindAttic.Log.Tests/LampReaderSettingsTests.cs` | M.LOGS-T70 | assigned | debt: the Reader settings tests plus the assembly-wide fixture |
| `MindAttic.Log.Tests/LogFilterTests.cs` | M.LOGS-T63 | assigned | M.LOGS-T2 describes it, now seated there |
| `MindAttic.Log.Tests/LogQueryServiceDiscoverAppsTests.cs` | M.LOGS-T63 | assigned | M.LOGS-T3, now seated there |
| `MindAttic.Log.Tests/LogQueryServiceTests.cs` | M.LOGS-T63 | assigned | M.LOGS-T2 and T3, now seated there |
| `MindAttic.Log.Tests/LogSchemaTests.cs` | M.LOGS-T51 | assigned |  |
| `MindAttic.Log.Tests/MindAttic.Log.Tests.csproj` | M.LOGS-T65 | assigned | build |
| `MindAttic.Log.Tests/MindAtticLogMigratorSqliteToSqlServerTests.cs` | M.LOGS-T32 | assigned | credit stood |
| `MindAttic.Log.Tests/MindAtticLogMigratorSqlServerTests.cs` | M.LOGS-T64 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorTests.cs` | M.LOGS-T64 | assigned |  |
| `MindAttic.Log.Tests/MindAtticSqliteSinkTests.cs` | M.LOGS-T50 | assigned | covers M.LOGS-T52 and T53 |
| `MindAttic.Log.Tests/ServiceCollectionExtensionsTests.cs` | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Extensions/LoggerConfigurationExtensions.cs` | M.LOGS-T67 | assigned | debt: store routing (M.LOGS-T29) with the other copy of the level map; credit to M.LOGS-T30 wrong |
| `MindAttic.Log/Extensions/ServiceCollectionExtensions.cs` | M.LOGS-T67 | assigned | debt: AddMindAtticLog (M.LOGS-T51) with a copied level map; credit to fix M.LOGS-T25 (unparented) discounted |
| `MindAttic.Log/Migration/MindAtticLogMigrator.cs` | M.LOGS-T69 | assigned | debt: legacy copy (M.LOGS-T64) and SQLite to SQL Server (M.LOGS-T32) in one class |
| `MindAttic.Log/MindAttic.Log.csproj` | M.LOGS-T71 | assigned | debt: unused references and stale description |
| `MindAttic.Log/MindAtticLogOptions.cs` | M.LOGS-T66 | assigned | built membrane: one options bag for the write path and the stores; credit to M.LOGS-T30 wrong |
| `MindAttic.Log/Models/LogEntry.cs` | M.LOGS-T51 | assigned | the strict schema; stale tier wording goes with M.LOGS-T71 |
| `MindAttic.Log/Models/LogSeverity.cs` | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Schema/LogSchema.cs` | M.LOGS-T51 | assigned | stale tier wording goes with M.LOGS-T71 |
| `MindAttic.Log/Sinks/LogEventFields.cs` | M.LOGS-T67 | assigned | debt: event to columns plus the third level table; credit to M.LOGS-T30 wrong |
| `MindAttic.Log/Sinks/MindAtticSqliteSink.cs` | M.LOGS-T68 | assigned | debt: WAL and prune (M.LOGS-T52, T53) with batching repeated in the SQL Server sink |
| `MindAttic.Log/Sinks/MindAtticSqlServerSink.cs` | M.LOGS-T68 | assigned | debt: M.LOGS-T30 with the repeated batching; credit to M.LOGS-T32 wrong |
| `MindAttic.Log/Stores/ILogStore.cs` | M.LOGS-T29 | assigned | credit stood |
| `MindAttic.Log/Stores/LogStoreRegistry.cs` | M.LOGS-T29 | assigned | the provider registry; credit to M.LOGS-T30 wrong |
| `MindAttic.Log/Stores/SqliteLogStore.cs` | M.LOGS-T29 | assigned | credit stood |
| `MindAttic.Log/Stores/SqlServerLogStore.cs` | M.LOGS-T30 | assigned | credit stood |
| `nuget.config` | M.LOGS-T65 | assigned | build |
| `run.bat` | M.LOGS-T55 | assigned | vendor: written by the Agency run menu |
| `run.ps1` | M.LOGS-T55 | assigned | the story names it; cross-repo credit MAT-T304 discounted |
| `tools/codex.ps1` | M.LOGS-T65 | assigned | repo tooling; a drifted copy with no owner script (R35, reported) |

## Every file

| Path | Status | Ticket | From | Other tickets in its history |
|---|---|---|---|---|
| `Directory.Build.props` | accounted | M.LOGS-T65 | assigned |  |
| `MindAttic.Log.Reader/App.xaml` | accounted | M.LOGS-T66 | assigned |  |
| `MindAttic.Log.Reader/App.xaml.cs` | accounted | M.LOGS-T66 | assigned |  |
| `MindAttic.Log.Reader/MainWindow.xaml` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/MainWindow.xaml.cs` | accounted | M.LOGS-T54 | assigned |  |
| `MindAttic.Log.Reader/Services/ILogStoreReader.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/Services/LogFilter.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/Services/LogQueryService.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/Services/LogRows.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/Services/LogSource.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/Services/ReaderSettings.cs` | accounted | M.LOGS-T20 | assigned |  |
| `MindAttic.Log.Reader/Services/ReaderSettingsStore.cs` | accounted | M.LOGS-T20 | assigned |  |
| `MindAttic.Log.Reader/Services/SqliteLogStoreReader.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/Services/SqlServerLogStoreReader.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/wwwroot/app.css` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/wwwroot/app.js` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/wwwroot/index.html` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LampReaderSettingsTests.cs` | accounted | M.LOGS-T70 | assigned |  |
| `MindAttic.Log.Tests/LogFilterTests.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LogQueryServiceDiscoverAppsTests.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LogQueryServiceTests.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LogSchemaTests.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorSqliteToSqlServerTests.cs` | accounted | M.LOGS-T32 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorSqlServerTests.cs` | accounted | M.LOGS-T64 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorTests.cs` | accounted | M.LOGS-T64 | assigned |  |
| `MindAttic.Log.Tests/MindAtticSqliteSinkTests.cs` | accounted | M.LOGS-T50 | assigned |  |
| `MindAttic.Log.Tests/ServiceCollectionExtensionsTests.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Extensions/LoggerConfigurationExtensions.cs` | accounted | M.LOGS-T67 | assigned |  |
| `MindAttic.Log/Extensions/ServiceCollectionExtensions.cs` | accounted | M.LOGS-T67 | assigned |  |
| `MindAttic.Log/Migration/MindAtticLogMigrator.cs` | accounted | M.LOGS-T69 | assigned |  |
| `MindAttic.Log/MindAtticLogOptions.cs` | accounted | M.LOGS-T66 | assigned |  |
| `MindAttic.Log/Models/LogEntry.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Models/LogSeverity.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Schema/LogSchema.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Sinks/LogEventFields.cs` | accounted | M.LOGS-T67 | assigned |  |
| `MindAttic.Log/Sinks/MindAtticSqliteSink.cs` | accounted | M.LOGS-T68 | assigned |  |
| `MindAttic.Log/Sinks/MindAtticSqlServerSink.cs` | accounted | M.LOGS-T68 | assigned |  |
| `MindAttic.Log/Stores/ILogStore.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Stores/LogStoreRegistry.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Stores/SqliteLogStore.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Stores/SqlServerLogStore.cs` | accounted | M.LOGS-T30 | assigned |  |
| `run.ps1` | accounted | M.LOGS-T55 | assigned |  |
| `tools/codex.ps1` | accounted | M.LOGS-T65 | assigned |  |
