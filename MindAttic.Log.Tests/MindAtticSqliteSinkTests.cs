using Microsoft.Data.Sqlite;
using MindAttic.Log.Schema;
using MindAttic.Log.Sinks;
using NUnit.Framework;
using Serilog.Events;
using Serilog.Parsing;

namespace MindAttic.Log.Tests;

public class MindAtticSqliteSinkTests
{
    private string dbPath = null!;

    [SetUp]
    public void SetUp() => dbPath = Path.Combine(Path.GetTempPath(), $"mindattic-log-sink-tests-{Guid.NewGuid()}.db");

    [TearDown]
    public void TearDown()
    {
        // Microsoft.Data.Sqlite pools native connections by default, which keeps a file handle
        // open past the managed SqliteConnection's Dispose — clear the pool first or deleting
        // the just-closed db file races the pool's own cleanup.
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
        foreach (var suffix in new[] { "-wal", "-shm" })
            if (File.Exists(dbPath + suffix)) File.Delete(dbPath + suffix);
    }

    [Test]
    public void Emit_Then_Dispose_Flushes_A_Readable_Row()
    {
        using (var sink = new MindAtticSqliteSink(dbPath, application: "MindAttic.Log.Tests"))
        {
            var template = new MessageTemplateParser().Parse("Hello {Name}");
            var properties = new[] { new LogEventProperty("Name", new ScalarValue("World")) };
            var logEvent = new LogEvent(DateTimeOffset.UtcNow, LogEventLevel.Warning, null, template, properties);
            sink.Emit(logEvent);
        } // Dispose() forces a flush

        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT Level, Application, Message, MessageTemplate, PropertiesJson FROM {LogSchema.TableName};";
        using var reader = command.ExecuteReader();

        Assert.That(reader.Read(), Is.True, "Expected one row after flush.");
        Assert.Multiple(() =>
        {
            Assert.That(reader.GetInt32(0), Is.EqualTo((int)Models.LogSeverity.Warning));
            Assert.That(reader.GetString(1), Is.EqualTo("MindAttic.Log.Tests"));
            Assert.That(reader.GetString(2), Is.EqualTo("Hello \"World\""));
            Assert.That(reader.GetString(3), Is.EqualTo("Hello {Name}"));
            Assert.That(reader.GetString(4), Does.Contain("World"));
        });
    }

    [Test]
    public void Constructor_Creates_Table_Even_With_No_Events_Emitted()
    {
        using (new MindAtticSqliteSink(dbPath, application: "MindAttic.Log.Tests")) { }
        Assert.That(File.Exists(dbPath), Is.True);
    }

    [Test]
    public void PruneOldRows_Deletes_Rows_Older_Than_RetainedDays_But_Keeps_Newer_Ones()
    {
        using var sink = new MindAtticSqliteSink(dbPath, application: "MindAttic.Log.Tests", retainedDays: 30);

        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString()))
        {
            connection.Open();
            InsertRow(connection, DateTime.UtcNow.AddDays(-60), "too old");
            InsertRow(connection, DateTime.UtcNow.AddDays(-1), "recent");
        }

        sink.PruneOldRows();

        using var verify = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString());
        verify.Open();
        using var command = verify.CreateCommand();
        command.CommandText = $"SELECT Message FROM {LogSchema.TableName};";
        using var reader = command.ExecuteReader();
        var messages = new List<string>();
        while (reader.Read()) messages.Add(reader.GetString(0));

        Assert.That(messages, Is.EqualTo(new[] { "recent" }));
    }

    // M.LOGS-T5: batching and the M.LOGS-LAW-3 contract (a logging failure never becomes an
    // application failure). LAW-3 is read as never-throw at construction too (M.LOGS-T78): a bad
    // DbPath drops batches instead of failing the host, as the SQL Server sink already does.

    private static LogEvent Event(string message) =>
        new(DateTimeOffset.UtcNow, LogEventLevel.Information, null, new MessageTemplateParser().Parse(message), []);

    private long CountRows()
    {
        SqliteConnection.ClearAllPools();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath, Mode = SqliteOpenMode.ReadOnly }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT COUNT(*) FROM {LogSchema.TableName};";
        return (long)command.ExecuteScalar()!;
    }

    [Test]
    public void Reaching_BatchSize_Flushes_Without_Dispose()
    {
        using var sink = new MindAtticSqliteSink(dbPath, "MindAttic.Log.Tests", batchSize: 3, flushInterval: TimeSpan.FromHours(1));
        sink.Emit(Event("one"));
        sink.Emit(Event("two"));
        Assert.That(CountRows(), Is.EqualTo(0), "Below the batch size nothing is written yet.");
        sink.Emit(Event("three"));
        Assert.That(CountRows(), Is.EqualTo(3));
    }

    [Test]
    public void The_Flush_Timer_Flushes_A_Partial_Batch()
    {
        using var sink = new MindAtticSqliteSink(dbPath, "MindAttic.Log.Tests", batchSize: 1000, flushInterval: TimeSpan.FromMilliseconds(100));
        sink.Emit(Event("timer"));
        Assert.That(() => CountRows(), Is.EqualTo(1).After(5000, 50));
    }

    [Test]
    public void Every_Event_In_One_Batch_Persists()
    {
        using (var sink = new MindAtticSqliteSink(dbPath, "MindAttic.Log.Tests", batchSize: 1000, flushInterval: TimeSpan.FromHours(1)))
            for (var i = 0; i < 50; i++) sink.Emit(Event($"event {i}"));
        Assert.That(CountRows(), Is.EqualTo(50));
    }

    [Test]
    public void Emit_And_Dispose_Never_Throw_When_The_Database_Becomes_Unwritable()
    {
        var sink = new MindAtticSqliteSink(dbPath, "MindAttic.Log.Tests", batchSize: 2, flushInterval: TimeSpan.FromHours(1));
        SqliteConnection.ClearAllPools();
        File.Delete(dbPath);
        Directory.CreateDirectory(dbPath); // the database path is now a folder: every open fails
        try
        {
            Assert.DoesNotThrow(() => { sink.Emit(Event("a")); sink.Emit(Event("b")); sink.Emit(Event("c")); });
            Assert.DoesNotThrow(sink.Dispose);
        }
        finally { Directory.Delete(dbPath); }
    }

    [Test]
    public void PruneOldRows_Swallows_Storage_Errors()
    {
        using var sink = new MindAtticSqliteSink(dbPath, "MindAttic.Log.Tests", flushInterval: TimeSpan.FromHours(1));
        SqliteConnection.ClearAllPools();
        File.Delete(dbPath);
        Directory.CreateDirectory(dbPath);
        try { Assert.DoesNotThrow(sink.PruneOldRows); }
        finally { Directory.Delete(dbPath); }
    }

    [Test]
    public void RetainedDays_Of_Zero_Starts_No_Retention_Sweep()
    {
        using var sink = new MindAtticSqliteSink(dbPath, "MindAttic.Log.Tests", retainedDays: 0,
            flushInterval: TimeSpan.FromHours(1), retentionInterval: TimeSpan.FromMilliseconds(20));
        using (var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString()))
        {
            connection.Open();
            InsertRow(connection, DateTime.UtcNow.AddDays(-4000), "ancient");
        }
        Thread.Sleep(300);
        Assert.That(CountRows(), Is.EqualTo(1));
    }

    [Test]
    public void Constructor_Creates_A_Missing_Folder_And_Turns_On_WAL()
    {
        var folder = Path.Combine(Path.GetTempPath(), $"mindattic-log-sink-tests-{Guid.NewGuid()}", "nested");
        var nested = Path.Combine(folder, "MindAttic.Log.db");
        try
        {
            using (new MindAtticSqliteSink(nested, "MindAttic.Log.Tests")) { }
            SqliteConnection.ClearAllPools();
            using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = nested }.ToString());
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "PRAGMA journal_mode;";
            Assert.That(command.ExecuteScalar(), Is.EqualTo("wal"));
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            Directory.Delete(Path.GetDirectoryName(folder)!, recursive: true);
        }
    }

    [Test]
    public void Constructor_Never_Throws_For_A_Path_It_Cannot_Create()
    {
        // A file where the folder should be: creating the folder fails (M.LOGS-T78).
        var blocker = Path.Combine(Path.GetTempPath(), $"mindattic-log-sink-blocker-{Guid.NewGuid()}");
        File.WriteAllText(blocker, "");
        try
        {
            MindAtticSqliteSink? sink = null;
            Assert.DoesNotThrow(() => sink = new MindAtticSqliteSink(Path.Combine(blocker, "MindAttic.Log.db"), "MindAttic.Log.Tests", batchSize: 1));
            Assert.DoesNotThrow(() => sink!.Emit(Event("dropped")));
            Assert.DoesNotThrow(sink!.Dispose);
        }
        finally { File.Delete(blocker); }
    }

    private static void InsertRow(SqliteConnection connection, DateTime timestampUtc, string message)
    {
        using var insert = connection.CreateCommand();
        insert.CommandText = $"""
            INSERT INTO {LogSchema.TableName} (TimestampUtc, Level, Application, Message)
            VALUES ($timestampUtc, 2, 'MindAttic.Log.Tests', $message);
            """;
        insert.Parameters.AddWithValue("$timestampUtc", timestampUtc.ToString("o"));
        insert.Parameters.AddWithValue("$message", message);
        insert.ExecuteNonQuery();
    }
}
