using System.IO;
using Microsoft.Data.Sqlite;
using MindAttic.Log.Models;
using MindAttic.Log.Schema;
using MindAttic.Log.Stores;
using MindAttic.Vault.Paths;

namespace MindAttic.Log.Reader.Services;

/// <summary>Reads the <see cref="SqliteLogStore"/>: each app's standalone <c>MindAttic.Log.db</c>
/// (see docs/BIBLE.md §4). Opens connections read-only (the Reader is a viewer, never a writer, and
/// WAL mode means it can read while an app keeps logging — see
/// MindAttic.Log/Sinks/MindAtticSqliteSink.cs).</summary>
public sealed class SqliteLogStoreReader : ILogStoreReader
{
    /// <summary>How long a query waits on a locked database (a running query is not limited by it). The default, 30 s, is
    /// as long as the Electron page waits for an answer, so one locked store cost every other store's rows (M.LOGS-T136).</summary>
    private const int LockedSeconds = 5;

    public string Store => SqliteLogStore.StoreName;

    /// <summary>Every app with a database under Vault's <c>Logging</c> bucket
    /// (<c>%APPDATA%\MindAttic\Logging\&lt;appId&gt;\MindAttic.Log.db</c>).</summary>
    public IReadOnlyList<LogSource> Discover(ReaderSettings settings, Action<LogStoreFailure> onFailure)
    {
        var bucket = VaultPaths.RoamingBucket(VaultPaths.LoggingBucket);
        if (!Directory.Exists(bucket)) return [];

        // A bucket that cannot be listed throws here; LogQueryService skips this reader and logs why (M.LOGS-T72).
        var sources = new List<LogSource>();
        foreach (var appDirectory in Directory.GetDirectories(bucket).OrderBy(d => d, StringComparer.OrdinalIgnoreCase))
        {
            var appId = System.IO.Path.GetFileName(appDirectory);
            var dbPath = System.IO.Path.Combine(appDirectory, "MindAttic.Log.db");
            if (File.Exists(dbPath)) sources.Add(new LogSource { Store = Store, AppId = appId, Path = dbPath });
        }
        return sources;
    }

    public async Task<IReadOnlyList<LogEntry>> QueryAsync(LogSource source, LogFilter filter, Action<string> onFailure, CancellationToken cancel = default)
    {
        var file = new FileInfo(source.Path);
        if (!file.Exists)
        {
            onFailure("The log file is missing or can't be opened.");
            return [];
        }

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = source.Path,
            Mode = SqliteOpenMode.ReadOnly,
            DefaultTimeout = LockedSeconds,
        }.ToString();

        await using var connection = new SqliteConnection(connectionString);
        var results = new List<LogEntry>();
        try
        {
            await connection.OpenAsync(cancel);
            // Microsoft.Data.Sqlite runs synchronously, so a cancelled search stops the statement itself.
            await using var interrupt = cancel.Register(() => SQLitePCL.raw.sqlite3_interrupt(connection.Handle));

            var (where, parameters) = BuildWhere(filter);
            var sql = $"""
                SELECT {LogRows.SelectColumns}
                FROM {LogSchema.TableName}
                {where}
                ORDER BY TimestampUtc DESC
                LIMIT $maxResults;
                """;

            await using var command = connection.CreateCommand();
            command.CommandText = sql;
            foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
            command.Parameters.AddWithValue("$maxResults", filter.MaxResults);

            await using var reader = await command.ExecuteReaderAsync(cancel);
            while (await reader.ReadAsync(cancel)) results.Add(LogRows.Read(reader));
            return results;
        }
        // Out of time: the newest matches read so far. Any other error is the store's own, even past the deadline
        // (a locked database is only given up on after SQLite's busy timeout).
        catch (Exception ex) when (cancel.IsCancellationRequested
            && ex is OperationCanceledException or SqliteException { SqliteErrorCode: SQLitePCL.raw.SQLITE_INTERRUPT }) { return results; }
        // A zero-length file is a valid SQLite database nothing was ever logged to: empty, not unreadable.
        catch (SqliteException) when (file.Length == 0) { return results; }
        catch (Exception ex) // e.g. locked, damaged or not a MindAttic.Log database
        {
            onFailure(ex.Message);
            return results;
        }
    }

    private static (string Where, List<(string Name, object Value)> Parameters) BuildWhere(LogFilter filter)
    {
        var clauses = new List<string>();
        var parameters = new List<(string, object)>();

        if (filter.SinceUtc is { } since) { clauses.Add("TimestampUtc >= $since"); parameters.Add(("$since", since.ToString("o"))); }
        if (filter.UntilUtc is { } until) { clauses.Add("TimestampUtc <= $until"); parameters.Add(("$until", until.ToString("o"))); }
        if (filter.MinLevel is { } minLevel) { clauses.Add("Level >= $minLevel"); parameters.Add(("$minLevel", minLevel)); }
        if (!string.IsNullOrWhiteSpace(filter.Application)) { clauses.Add("Application = $application"); parameters.Add(("$application", filter.Application)); }
        if (!string.IsNullOrWhiteSpace(filter.Category)) { clauses.Add("Category LIKE $category ESCAPE '\\'"); parameters.Add(("$category", $"%{LogRows.EscapeLike(filter.Category)}%")); }
        if (!string.IsNullOrWhiteSpace(filter.SearchText)) { clauses.Add("Message LIKE $searchText ESCAPE '\\'"); parameters.Add(("$searchText", $"%{LogRows.EscapeLike(filter.SearchText)}%")); }

        var where = clauses.Count == 0 ? "" : "WHERE " + string.Join(" AND ", clauses);
        return (where, parameters);
    }
}
