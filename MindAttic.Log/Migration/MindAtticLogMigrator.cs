namespace MindAttic.Log.Migration;

/// <summary>
/// The host-invoked log migrations, both one-shot and never automatic; the host passes the source
/// and destination it already has, this library never resolves them (M.LOGS-LAW-2).
/// <list type="bullet">
///   <item><description><see cref="MigrateFromSqlServerAsync"/> and <see cref="MigrateFromSqliteAsync"/>
///     copy historical rows out of the retired SQL Server / app-owned-SQLite tiers into an app's
///     standalone <c>MindAttic.Log.db</c> (M.LOGS-T64, docs/MIGRATION.md "Phase 2"). Dropping the
///     source table is opt-in (<c>dropSource: true</c>) and runs only after every row copied
///     (docs/BIBLE.md §3).</description></item>
///   <item><description><see cref="MigrateSqliteToSqlServerAsync"/> copies an app's standalone
///     <c>MindAttic.Log.db</c> into the SQL Server store's shared database (M.LOGS-T32), for an app
///     moving onto <see cref="Stores.SqlServerLogStore"/>; the source file is only read.</description></item>
/// </list>
/// <para>
/// Every path is idempotent by a per-<c>Application</c> watermark: a re-run after a partial failure
/// copies only source rows newer than the newest destination row (capped at the app's newest source
/// row, so whatever the app has logged since doesn't hide its history). Rows sharing the watermark's
/// exact timestamp are not re-copied, an accepted gap for a never-repeated migration, not a general
/// dedup guarantee.
/// </para>
/// </summary>
public static class MindAtticLogMigrator
{
    public static Task<int> MigrateFromSqlServerAsync(
        string sourceConnectionString, string destDbPath, bool dropSource = false, CancellationToken cancel = default) =>
        LegacyLogMigrator.FromSqlServerAsync(sourceConnectionString, destDbPath, dropSource, cancel);

    public static Task<int> MigrateFromSqliteAsync(
        string sourceDbPath, string destDbPath, bool dropSource = false, CancellationToken cancel = default) =>
        LegacyLogMigrator.FromSqliteAsync(sourceDbPath, destDbPath, dropSource, cancel);

    /// <summary>
    /// Copies an app's standalone <c>MindAttic.Log.db</c> into the SQL Server store's shared database.
    /// The connection string is the one the app's <see cref="MindAtticLogOptions.ConnectionString"/>
    /// holds; one that names no database gets <see cref="Sinks.MindAtticSqlServerSink.DefaultDatabase"/>,
    /// and the database and table are created when missing, as the sink does. Rows keep their own
    /// <c>Application</c>, so other apps' rows in the shared database are untouched, and commit in
    /// batches of <paramref name="batchSize"/>, so a re-run after a failure resumes from the last
    /// committed batch.
    /// </summary>
    public static Task<int> MigrateSqliteToSqlServerAsync(
        string sourceDbPath, string destConnectionString, int batchSize = 1000, CancellationToken cancel = default) =>
        SqliteToSqlServerMigrator.MigrateAsync(sourceDbPath, destConnectionString, batchSize, cancel);
}
