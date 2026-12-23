using Microsoft.Extensions.Logging;
using MindAttic.Log.Models;

namespace MindAttic.Log.Reader.Services;

/// <summary>
/// Read-only query layer over every app's logs, whichever <see cref="MindAttic.Log.Stores.ILogStore"/>
/// they were written through (M.LOGS-T31): standalone SQLite files under Vault's <c>Logging</c> bucket
/// and the SQL Server databases configured in <see cref="ReaderSettings.SqlServerDatabases"/>. Each
/// store's discovery and querying live in its <see cref="ILogStoreReader"/>.
/// </summary>
public sealed class LogQueryService(ReaderSettingsStore? settingsStore = null, ILogger<LogQueryService>? logger = null)
{
    private readonly IReadOnlyList<ILogStoreReader> readers = [new SqliteLogStoreReader(), new SqlServerLogStoreReader()];

    /// <summary>Lists every app with logs in any store, ordered by app id — this is what drives the
    /// Reader's app switcher instead of a manual folder/file picker. A store whose discovery throws is
    /// skipped, logged and reported to <paramref name="onFailure"/>, so one unreadable store never hides
    /// the others (M.LOGS-T72) nor goes unnoticed (M.LOGS-T136).</summary>
    public IReadOnlyList<LogSource> DiscoverApps(Action<LogStoreFailure>? onFailure = null)
    {
        void Report(LogStoreFailure failure)
        {
            LogFailure(failure);
            onFailure?.Invoke(failure);
        }

        var settings = settingsStore?.Load() ?? new ReaderSettings();
        var sources = new List<LogSource>();
        foreach (var reader in readers)
        {
            try { sources.AddRange(reader.Discover(settings, Report)); }
            catch (Exception ex)
            {
                logger?.LogWarning(ex, "Skipped the {Store} log store: its apps could not be listed.", reader.Store);
                onFailure?.Invoke(new LogStoreFailure(reader.Store, "every app in this kind of store", ex.Message));
            }
        }
        return sources
            .OrderBy(source => source.AppId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>Searches every given source at once with the same filter (M.LOGS-T60): the stores are
    /// queried in parallel on worker threads (SQLite's async calls run synchronously), each for at
    /// most <see cref="ReaderSettings.SearchSecondsPerApp"/>, after which it keeps the newest matches
    /// it found (M.LOGS-T127). The newest <see cref="LogFilter.MaxResults"/> matches across all of
    /// them come back. A source that fails is reported to
    /// <paramref name="onFailure"/>, in source order, and the others still answer (M.LOGS-T136).</summary>
    public async Task<IReadOnlyList<LogEntry>> SearchAsync(IEnumerable<LogSource> sources, LogFilter filter, CancellationToken cancel = default,
        Action<LogStoreFailure>? onFailure = null)
    {
        var perApp = TimeSpan.FromSeconds(Math.Max(1, (settingsStore?.Load() ?? new ReaderSettings()).SearchSecondsPerApp));
        var list = sources.ToList();
        var perSource = new IReadOnlyList<LogEntry>[list.Count];
        var failures = new LogStoreFailure?[list.Count];
        await Parallel.ForEachAsync(Enumerable.Range(0, list.Count), cancel, async (i, token) =>
        {
            using var cap = CancellationTokenSource.CreateLinkedTokenSource(token);
            cap.CancelAfter(perApp);
            perSource[i] = await QueryAsync(list[i], filter, cap.Token, failure => failures[i] = failure);
        });
        foreach (var failure in failures)
            if (failure is not null) onFailure?.Invoke(failure);
        return perSource
            .SelectMany(entries => entries)
            .OrderByDescending(entry => entry.TimestampUtc)
            .Take(filter.MaxResults)
            .ToList();
    }

    /// <summary>The newest matches in one source. A source that can't be read is logged and reported to
    /// <paramref name="onFailure"/>, and the rows read before it failed come back (M.LOGS-T136).</summary>
    public Task<IReadOnlyList<LogEntry>> QueryAsync(LogSource source, LogFilter filter, CancellationToken cancel = default,
        Action<LogStoreFailure>? onFailure = null)
    {
        var reader = readers.FirstOrDefault(r => string.Equals(r.Store, source.Store, StringComparison.OrdinalIgnoreCase));
        return reader?.QueryAsync(source, filter, Report, cancel) ?? Task.FromResult<IReadOnlyList<LogEntry>>([]);

        void Report(string message)
        {
            var failure = new LogStoreFailure(source.Key, source.DisplayLabel, message);
            LogFailure(failure);
            onFailure?.Invoke(failure);
        }
    }

    private void LogFailure(LogStoreFailure failure) =>
        logger?.LogWarning("The log store {Source} ({Label}) could not be read: {Reason}", failure.Source, failure.Label, failure.Message);
}
