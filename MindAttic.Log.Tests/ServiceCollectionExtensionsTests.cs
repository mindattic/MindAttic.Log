using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MindAttic.Log.Extensions;
using NUnit.Framework;

namespace MindAttic.Log.Tests;

public class ServiceCollectionExtensionsTests
{
    private string dbPath = null!;

    [SetUp]
    public void SetUp() => dbPath = Path.Combine(Path.GetTempPath(), $"mindattic-log-di-tests-{Guid.NewGuid()}.db");

    [TearDown]
    public void TearDown()
    {
        SqliteConnection.ClearAllPools();
        if (File.Exists(dbPath)) File.Delete(dbPath);
    }

    /// <summary>
    /// AddSerilog alone (outside of ILoggingBuilder) does not register the open generic
    /// ILogger&lt;T&gt;/ILoggerFactory services — only AddLogging(builder => builder.AddSerilog(...))
    /// does. Caught originally by Automata's integration test when AddMindAtticLog used the former;
    /// kept here so the regression can't come back silently. See docs/MIGRATION.md.
    /// </summary>
    [Test]
    public void AddMindAtticLog_Makes_ILogger_Of_T_Resolvable()
    {
        var services = new ServiceCollection();
        services.AddMindAtticLog(o =>
        {
            o.Application = "MindAttic.Log.Tests";
            o.DbPath = dbPath;
        });

        using var provider = services.BuildServiceProvider();
        var logger = provider.GetRequiredService<ILogger<ServiceCollectionExtensionsTests>>();

        Assert.That(logger, Is.Not.Null);
        Assert.DoesNotThrow(() => logger.LogInformation("Resolved and callable."));
    }
    // M.LOGS-T6: registration validation and levels, end to end through ILogger<T>.

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void WriteToMindAtticLog_Throws_For_A_Missing_DbPath(string? path)
    {
        var options = new MindAtticLogOptions { Application = "MindAttic.Log.Tests", DbPath = path };
        Assert.Throws<InvalidOperationException>(() => new Serilog.LoggerConfiguration().WriteToMindAtticLog(options));
    }

    [TestCase("")]
    [TestCase("   ")]
    public void AddMindAtticLog_Throws_For_A_Blank_Application(string application) =>
        Assert.Throws<InvalidOperationException>(() =>
            new ServiceCollection().AddMindAtticLog(o => { o.Application = application; o.DbPath = dbPath; }));

    [Test]
    public void MinimumLevel_And_Application_Hold_End_To_End()
    {
        using (var provider = new ServiceCollection()
                   .AddMindAtticLog(o => { o.Application = "MindAttic.Log.Tests.Levels"; o.DbPath = dbPath; o.MinimumLevel = Models.LogSeverity.Warning; })
                   .BuildServiceProvider())
        {
            var logger = provider.GetRequiredService<ILogger<ServiceCollectionExtensionsTests>>();
            logger.LogDebug("below");
            logger.LogInformation("below too");
            logger.LogWarning("at");
            logger.LogError("above");
        } // disposing the provider disposes the Serilog logger, which flushes the sink

        SqliteConnection.ClearAllPools();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = dbPath }.ToString());
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"SELECT Level, Application, Message FROM {Schema.LogSchema.TableName} ORDER BY Id;";
        using var reader = command.ExecuteReader();
        var rows = new List<(int Level, string Application, string Message)>();
        while (reader.Read()) rows.Add((reader.GetInt32(0), reader.GetString(1), reader.GetString(2)));

        Assert.That(rows, Is.EqualTo(new[]
        {
            ((int)Models.LogSeverity.Warning, "MindAttic.Log.Tests.Levels", "at"),
            ((int)Models.LogSeverity.Error, "MindAttic.Log.Tests.Levels", "above"),
        }));
    }

    [Test]
    public void RetainedDays_Reaches_The_Sink()
    {
        var sink = new Stores.SqliteLogStore().CreateSink(new MindAtticLogOptions { Application = "MindAttic.Log.Tests", DbPath = dbPath, RetainedDays = 7 });
        try
        {
            var field = typeof(Sinks.MindAtticSqliteSink).GetField("retainedDays", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.That(field?.GetValue(sink), Is.EqualTo(7));
        }
        finally { (sink as IDisposable)?.Dispose(); }
    }
}