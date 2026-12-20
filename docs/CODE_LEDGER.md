# Code ledger: MindAttic.Log

Every tracked source file and the ticket in this repo's tree that accounts for it (MAT-T484; method:
`mindattic-agent-standard/docs/build-up.md`). Regenerate with
`tickets ledger MindAttic.Log`. Rows marked `assigned`
are written by agents and kept on regeneration; a folder row (ending in `/`) covers every file under it.

**Accounted: 50 of 50 files (100%).** Unseated: 0. Unaccounted: 0.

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
| `MindAttic.Log.Reader.Core/Services/ILogStoreReader.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader.Core/Services/LogFilter.cs` | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/LogIssues.cs` | M.LOGS-T60 | assigned | issue grouping (built by M.LOGS-T60; name credit to M.LOGS-T43 wrong) |
| `MindAttic.Log.Reader.Core/Services/LogQueryService.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader.Core/Services/LogRows.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader.Core/Services/LogSource.cs` | M.LOGS-T31 | assigned | credit stood |
| `MindAttic.Log.Reader.Core/Services/ReaderPage.cs` | M.LOGS-T73 | assigned | the only shapes sent to the page (built by fix M.LOGS-T73; name credit to M.LOGS-T31 wrong), every-app key from M.LOGS-T60 |
| `MindAttic.Log.Reader.Core/Services/ReaderSettings.cs` | M.LOGS-T20 | assigned | the Vault manifest is the story's subject; credit to M.LOGS-T31 wrong |
| `MindAttic.Log.Reader.Core/Services/ReaderSettingsStore.cs` | M.LOGS-T20 | assigned | credit stood |
| `MindAttic.Log.Reader.Core/Services/SqliteLogStoreReader.cs` | M.LOGS-T31 | assigned | credit stood; fix M.LOGS-T72 follows |
| `MindAttic.Log.Reader.Core/Services/SqlServerLogStoreReader.cs` | M.LOGS-T31 | assigned | credit stood; fix M.LOGS-T73 follows |
| `MindAttic.Log.Reader/wwwroot/` | M.LOGS-T63 | assigned | the browse and filter page |
| `MindAttic.Log.slnx` | M.LOGS-T65 | assigned | build |
| `MindAttic.Log.Tests/LampReaderSettingsTests.cs` | M.LOGS-T20 | assigned | the Reader settings tests only, since M.LOGS-T70 |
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
| `MindAttic.Log.Tests/TestVaultRoots.cs` | M.LOGS-T65 | assigned | test assembly fixture (moved out by M.LOGS-T70) |
| `MindAttic.Log/Extensions/LoggerConfigurationExtensions.cs` | M.LOGS-T29 | assigned | store routing; level map moved to LogSeverityMap by M.LOGS-T67 |
| `MindAttic.Log/Extensions/ServiceCollectionExtensions.cs` | M.LOGS-T51 | assigned | AddMindAtticLog; level map moved to LogSeverityMap by M.LOGS-T67 |
| `MindAttic.Log/Migration/LegacyLogMigrator.cs` | M.LOGS-T64 | assigned | legacy tiers into the standalone db (split out by M.LOGS-T69) |
| `MindAttic.Log/Migration/MindAtticLogMigrator.cs` | M.LOGS-T64 | assigned | the public entry for both migrations, forwarding (split by M.LOGS-T69); the SQL Server path is M.LOGS-T32's |
| `MindAttic.Log/Migration/SqliteToSqlServerMigrator.cs` | M.LOGS-T32 | assigned | standalone db into the shared SQL Server db (split out by M.LOGS-T69; name credit to M.LOGS-T30 wrong) |
| `MindAttic.Log/MindAttic.Log.csproj` | M.LOGS-T42 | assigned | package 4.0.0 (references and text fixed by M.LOGS-T71, version by M.LOGS-T43) |
| `MindAttic.Log/MindAtticLogOptions.cs` | M.LOGS-T66 | assigned | built membrane: one options bag for the write path and the stores; credit to M.LOGS-T30 wrong |
| `MindAttic.Log/Models/LogEntry.cs` | M.LOGS-T51 | assigned | the strict schema |
| `MindAttic.Log/Models/LogSeverity.cs` | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Models/LogSeverityMap.cs` | M.LOGS-T50 | assigned | the one severity map (built by M.LOGS-T67) |
| `MindAttic.Log/Schema/LogSchema.cs` | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Sinks/BatchedLogSink.cs` | M.LOGS-T50 | assigned | the batching both sinks share (built by M.LOGS-T68) |
| `MindAttic.Log/Sinks/LogEventFields.cs` | M.LOGS-T50 | assigned | event to columns, shared by both sinks; level table moved out by M.LOGS-T67 |
| `MindAttic.Log/Sinks/MindAtticSqliteSink.cs` | M.LOGS-T52 | assigned | WAL and prune (M.LOGS-T52, T53), never throws at start (M.LOGS-T78); batching in BatchedLogSink since M.LOGS-T68 |
| `MindAttic.Log/Sinks/MindAtticSqlServerSink.cs` | M.LOGS-T30 | assigned | the SQL Server sink; batching in BatchedLogSink since M.LOGS-T68 |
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
| `MindAttic.Log.Reader.Core/Services/ILogStoreReader.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/LogFilter.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/LogIssues.cs` | accounted | M.LOGS-T60 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/LogQueryService.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/LogRows.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/LogSource.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/ReaderPage.cs` | accounted | M.LOGS-T73 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/ReaderSettings.cs` | accounted | M.LOGS-T20 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/ReaderSettingsStore.cs` | accounted | M.LOGS-T20 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/SqliteLogStoreReader.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader.Core/Services/SqlServerLogStoreReader.cs` | accounted | M.LOGS-T31 | assigned |  |
| `MindAttic.Log.Reader/wwwroot/app.css` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/wwwroot/app.js` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Reader/wwwroot/index.html` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LampReaderSettingsTests.cs` | accounted | M.LOGS-T20 | assigned |  |
| `MindAttic.Log.Tests/LogFilterTests.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LogQueryServiceDiscoverAppsTests.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LogQueryServiceTests.cs` | accounted | M.LOGS-T63 | assigned |  |
| `MindAttic.Log.Tests/LogSchemaTests.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorSqliteToSqlServerTests.cs` | accounted | M.LOGS-T32 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorSqlServerTests.cs` | accounted | M.LOGS-T64 | assigned |  |
| `MindAttic.Log.Tests/MindAtticLogMigratorTests.cs` | accounted | M.LOGS-T64 | assigned |  |
| `MindAttic.Log.Tests/MindAtticSqliteSinkTests.cs` | accounted | M.LOGS-T50 | assigned |  |
| `MindAttic.Log.Tests/ServiceCollectionExtensionsTests.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log.Tests/TestVaultRoots.cs` | accounted | M.LOGS-T65 | assigned |  |
| `MindAttic.Log/Extensions/LoggerConfigurationExtensions.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Extensions/ServiceCollectionExtensions.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Migration/LegacyLogMigrator.cs` | accounted | M.LOGS-T64 | assigned |  |
| `MindAttic.Log/Migration/MindAtticLogMigrator.cs` | accounted | M.LOGS-T64 | assigned |  |
| `MindAttic.Log/Migration/SqliteToSqlServerMigrator.cs` | accounted | M.LOGS-T32 | assigned |  |
| `MindAttic.Log/MindAtticLogOptions.cs` | accounted | M.LOGS-T66 | assigned |  |
| `MindAttic.Log/Models/LogEntry.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Models/LogSeverity.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Models/LogSeverityMap.cs` | accounted | M.LOGS-T50 | assigned |  |
| `MindAttic.Log/Schema/LogSchema.cs` | accounted | M.LOGS-T51 | assigned |  |
| `MindAttic.Log/Sinks/BatchedLogSink.cs` | accounted | M.LOGS-T50 | assigned |  |
| `MindAttic.Log/Sinks/LogEventFields.cs` | accounted | M.LOGS-T50 | assigned |  |
| `MindAttic.Log/Sinks/MindAtticSqliteSink.cs` | accounted | M.LOGS-T52 | assigned |  |
| `MindAttic.Log/Sinks/MindAtticSqlServerSink.cs` | accounted | M.LOGS-T30 | assigned |  |
| `MindAttic.Log/Stores/ILogStore.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Stores/LogStoreRegistry.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Stores/SqliteLogStore.cs` | accounted | M.LOGS-T29 | assigned |  |
| `MindAttic.Log/Stores/SqlServerLogStore.cs` | accounted | M.LOGS-T30 | assigned |  |
| `run.ps1` | accounted | M.LOGS-T55 | assigned |  |
| `tools/codex.ps1` | accounted | M.LOGS-T65 | assigned |  |
