using Microsoft.Data.Sqlite;
using MindAttic.Log.Schema;
using Serilog.Events;

namespace MindAttic.Log.Sinks;

/// <summary>
/// Writes log events into an app's standalone <c>MindAttic.Log.db</c> using the shared
/// <see cref="LogSchema"/> — the one remaining tier (see docs/BIBLE.md §4); the path is resolved by
/// the host via <c>VaultPaths.LoggingDbPath</c>, never computed by this sink itself.
/// <para>
/// Batches through <see cref="BatchedLogSink"/> rather than one transaction per event — validated by
/// prior art (Blacklite/logdive: see docs/BIBLE.md §4) as the difference between SQLite keeping up
/// with write-heavy logging and falling behind it. WAL mode is turned on so the Log Reader can query
/// the file concurrently while the app keeps writing. The retention sweep (see <see cref="Prune"/>)
/// deletes old rows — the file is never rolled or replaced, so row-based retention is what keeps it
/// bounded.
/// </para>
/// </summary>
public sealed class MindAtticSqliteSink : BatchedLogSink
{
    private readonly string dbPath;
    private readonly string connectionString;
    private volatile bool schemaReady;

    public MindAtticSqliteSink(string dbPath, string application, int batchSize = 200,
        TimeSpan? flushInterval = null, int retainedDays = 365, TimeSpan? retentionInterval = null)
        : base(application, batchSize, flushInterval, retainedDays, retentionInterval)
    {
        this.dbPath = dbPath;
        connectionString = new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString();
        // Best effort now, so the file exists as soon as the app starts; a path that can't be
        // created or opened yet is retried by every flush instead of failing the host (M.LOGS-LAW-3,
        // M.LOGS-T78), the same discipline as the SQL Server sink.
        try { EnsureSchema(); }
        catch (Exception) { }
        StartTimers();
    }

    /// <summary>Creates the database's folder, turns on WAL and creates the table, once; throws when
    /// the path can't be created or opened, and the caller swallows it (M.LOGS-T78).</summary>
    private void EnsureSchema()
    {
        if (schemaReady) return;
        var directory = Path.GetDirectoryName(dbPath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA journal_mode=WAL;";
        pragma.ExecuteNonQuery();
        using var create = connection.CreateCommand();
        create.CommandText = LogSchema.CreateTableSqlite;
        create.ExecuteNonQuery();
        schemaReady = true;
    }

    private protected override void WriteBatch(IReadOnlyList<LogEvent> batch)
    {
        EnsureSchema();
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using var command = CreateInsertCommand(connection);
        command.Transaction = transaction;
        var timestampUtc = command.Parameters["$timestampUtc"];
        var level = command.Parameters["$level"];
        var applicationParam = command.Parameters["$application"];
        var category = command.Parameters["$category"];
        var message = command.Parameters["$message"];
        var messageTemplate = command.Parameters["$messageTemplate"];
        var exception = command.Parameters["$exception"];
        var propertiesJson = command.Parameters["$propertiesJson"];
        var correlationId = command.Parameters["$correlationId"];
        var machineNameParam = command.Parameters["$machineName"];

        foreach (var evt in batch)
        {
            timestampUtc.Value = evt.Timestamp.UtcDateTime.ToString("o");
            level.Value = (int)Models.LogSeverityMap.FromSerilog(evt.Level);
            applicationParam.Value = Application;
            category.Value = (object?)LogEventFields.SourceContextOf(evt) ?? DBNull.Value;
            message.Value = evt.RenderMessage();
            messageTemplate.Value = evt.MessageTemplate.Text;
            exception.Value = (object?)evt.Exception?.ToString() ?? DBNull.Value;
            propertiesJson.Value = (object?)LogEventFields.PropertiesOf(evt) ?? DBNull.Value;
            correlationId.Value = (object?)LogEventFields.CorrelationIdOf(evt) ?? DBNull.Value;
            machineNameParam.Value = MachineName;
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    /// <summary>The one INSERT of a row into the SQLite store, its ten parameters named after the
    /// columns (<c>$timestampUtc</c> to <c>$machineName</c>) and unbound; the sink and the legacy
    /// migration both write through it (M.LOGS-T69).</summary>
    internal static SqliteCommand CreateInsertCommand(SqliteConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = $"""
            INSERT INTO {LogSchema.TableName}
                (TimestampUtc, Level, Application, Category, Message, MessageTemplate, Exception, PropertiesJson, CorrelationId, MachineName)
            VALUES
                ($timestampUtc, $level, $application, $category, $message, $messageTemplate, $exception, $propertiesJson, $correlationId, $machineName);
            """;
        foreach (var name in new[] { "$timestampUtc", "$level", "$application", "$category", "$message", "$messageTemplate", "$exception", "$propertiesJson", "$correlationId", "$machineName" })
        {
            var parameter = command.CreateParameter();
            parameter.ParameterName = name;
            command.Parameters.Add(parameter);
        }
        return command;
    }

    /// <summary>
    /// Row-based retention — replaces the old no-database tier's file-count rolling now that every
    /// app writes one standalone, never-rolled <c>MindAttic.Log.db</c> (see docs/BIBLE.md §4):
    /// delete rows older than <see cref="BatchedLogSink.RetainedDays"/> and reclaim the freed space.
    /// </summary>
    private protected override void Prune()
    {
        EnsureSchema();
        var cutoff = DateTime.UtcNow.AddDays(-RetainedDays).ToString("o");
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using (var delete = connection.CreateCommand())
        {
            delete.CommandText = $"DELETE FROM {LogSchema.TableName} WHERE TimestampUtc < $cutoff;";
            var cutoffParam = delete.CreateParameter();
            cutoffParam.ParameterName = "$cutoff";
            cutoffParam.Value = cutoff;
            delete.Parameters.Add(cutoffParam);
            delete.ExecuteNonQuery();
        }
        using var vacuum = connection.CreateCommand();
        vacuum.CommandText = "VACUUM;";
        vacuum.ExecuteNonQuery();
    }
}
