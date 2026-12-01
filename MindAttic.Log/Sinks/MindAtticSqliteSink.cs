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
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""
            INSERT INTO {LogSchema.TableName}
                (TimestampUtc, Level, Application, Category, Message, MessageTemplate, Exception, PropertiesJson, CorrelationId, MachineName)
            VALUES
                ($timestampUtc, $level, $application, $category, $message, $messageTemplate, $exception, $propertiesJson, $correlationId, $machineName);
            """;
        var timestampUtc = command.CreateParameter(); timestampUtc.ParameterName = "$timestampUtc"; command.Parameters.Add(timestampUtc);
        var level = command.CreateParameter(); level.ParameterName = "$level"; command.Parameters.Add(level);
        var applicationParam = command.CreateParameter(); applicationParam.ParameterName = "$application"; command.Parameters.Add(applicationParam);
        var category = command.CreateParameter(); category.ParameterName = "$category"; command.Parameters.Add(category);
        var message = command.CreateParameter(); message.ParameterName = "$message"; command.Parameters.Add(message);
        var messageTemplate = command.CreateParameter(); messageTemplate.ParameterName = "$messageTemplate"; command.Parameters.Add(messageTemplate);
        var exception = command.CreateParameter(); exception.ParameterName = "$exception"; command.Parameters.Add(exception);
        var propertiesJson = command.CreateParameter(); propertiesJson.ParameterName = "$propertiesJson"; command.Parameters.Add(propertiesJson);
        var correlationId = command.CreateParameter(); correlationId.ParameterName = "$correlationId"; command.Parameters.Add(correlationId);
        var machineNameParam = command.CreateParameter(); machineNameParam.ParameterName = "$machineName"; command.Parameters.Add(machineNameParam);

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
