using System.Collections.Concurrent;
using Serilog.Core;
using Serilog.Events;

namespace MindAttic.Log.Sinks;

/// <summary>
/// The batching every store's sink shares (M.LOGS-T68): events queue in memory and are written as one
/// batch when <c>batchSize</c> is reached, when the flush timer fires and on dispose; a second timer
/// sweeps rows older than <c>retainedDays</c> (zero or negative: no sweep). A store's sink supplies
/// only how a batch is written and how old rows are pruned.
/// <para>
/// A log write must never take the host app down (M.LOGS-LAW-3): both run on bare
/// <see cref="System.Threading.Timer"/> callbacks, so any exception a store throws is swallowed here
/// and that batch is dropped.
/// </para>
/// </summary>
public abstract class BatchedLogSink : ILogEventSink, IDisposable
{
    private readonly ConcurrentQueue<LogEvent> pending = new();
    private readonly object flushLock = new();
    private readonly int batchSize;
    private readonly TimeSpan flushInterval;
    private readonly TimeSpan retentionInterval;
    private Timer? flushTimer;
    private Timer? retentionTimer;
    private int pendingCount;

    /// <summary>Only this library's stores derive from it.</summary>
    private protected BatchedLogSink(string application, int batchSize, TimeSpan? flushInterval, int retainedDays, TimeSpan? retentionInterval)
    {
        Application = application;
        MachineName = Environment.MachineName;
        this.batchSize = batchSize;
        RetainedDays = retainedDays;
        this.flushInterval = flushInterval ?? TimeSpan.FromSeconds(2);
        this.retentionInterval = retentionInterval ?? TimeSpan.FromHours(24);
    }

    /// <summary>The <c>Application</c> column every row of this sink carries.</summary>
    protected string Application { get; }

    /// <summary>The <c>MachineName</c> column every row of this sink carries.</summary>
    protected string MachineName { get; }

    /// <summary>How many days of rows the retention sweep keeps.</summary>
    internal int RetainedDays { get; }

    /// <summary>Starts the flush and retention timers; a store's constructor calls it last, once its
    /// own fields are set, so no timer callback sees a half-built sink.</summary>
    private protected void StartTimers()
    {
        flushTimer = new Timer(_ => Flush(), null, flushInterval, flushInterval);
        if (RetainedDays > 0)
            retentionTimer = new Timer(_ => PruneOldRows(), null, retentionInterval, retentionInterval);
    }

    public void Emit(LogEvent logEvent)
    {
        pending.Enqueue(logEvent);
        if (Interlocked.Increment(ref pendingCount) >= batchSize) Flush();
    }

    private void Flush()
    {
        if (pending.IsEmpty) return;
        lock (flushLock)
        {
            var batch = new List<LogEvent>();
            while (pending.TryDequeue(out var evt))
            {
                batch.Add(evt);
                Interlocked.Decrement(ref pendingCount);
            }
            if (batch.Count == 0) return;

            // Not just the store's own exception type: a full disk can surface as IOException, a
            // locked file as UnauthorizedAccessException, a down server as SqlException. Dropping
            // the batch on any failure is the tradeoff (M.LOGS-LAW-3).
            try { WriteBatch(batch); }
            catch (Exception) { }
        }
    }

    /// <summary>Writes one batch, in one transaction where the store has them; may throw.</summary>
    private protected abstract void WriteBatch(IReadOnlyList<LogEvent> batch);

    /// <summary>Deletes this sink's rows older than <see cref="RetainedDays"/>; may throw.</summary>
    private protected abstract void Prune();

    /// <summary>The retention sweep. Never throws (M.LOGS-LAW-3). Internal so tests can invoke it
    /// deterministically instead of racing the timer.</summary>
    internal void PruneOldRows()
    {
        try { Prune(); }
        catch (Exception) { } // best-effort housekeeping, same discipline as Flush
    }

    public void Dispose()
    {
        // Stop the timers and wait for a flush or sweep already running: its batch is off the queue,
        // so the Flush below would see nothing and return while that write is still in flight, and a
        // host exiting right after Dispose would lose it (M.LOGS-T79). Then write what is left.
        StopAndWait(flushTimer);
        StopAndWait(retentionTimer);
        Flush();
        GC.SuppressFinalize(this);
    }

    private static void StopAndWait(Timer? timer)
    {
        if (timer is null) return;
        using var done = new ManualResetEvent(false);
        if (timer.Dispose(done)) done.WaitOne(TimeSpan.FromSeconds(30));
    }
}
