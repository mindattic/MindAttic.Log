using MindAttic.Log.Models;
using MindAttic.Log.Stores;

namespace MindAttic.Log.Reader.Services;

/// <summary>The Reader's side of an <see cref="ILogStore"/> (M.LOGS-T31): finds the apps that logged
/// into that kind of store and queries one of them, read-only. <see cref="LogQueryService"/> asks
/// every reader for its sources and sends each query to the reader whose <see cref="Store"/> matches
/// <see cref="LogSource.Store"/>.</summary>
public interface ILogStoreReader
{
    /// <summary>The <see cref="ILogStore.Name"/> this reader understands, e.g. <c>"sqlite"</c>.</summary>
    string Store { get; }

    /// <summary>Every app with logs in this kind of store. A database that can't be reached contributes
    /// no apps and is reported to <paramref name="onFailure"/>; anything else that fails (a bucket that can't be
    /// listed) may throw, and <see cref="LogQueryService.DiscoverApps"/> skips this reader and reports it (M.LOGS-T72).</summary>
    IReadOnlyList<LogSource> Discover(ReaderSettings settings, Action<LogStoreFailure> onFailure);

    /// <summary>The newest entries of <paramref name="source"/> matching <paramref name="filter"/>.
    /// A store that is missing, unreachable, damaged or not a MindAttic.Log store never throws: the rows read before it
    /// failed come back and <paramref name="onFailure"/> gets the reason (M.LOGS-T136). When <paramref name="cancel"/>
    /// stops a search that was under way, the rows read so far are the answer, not a failure.</summary>
    Task<IReadOnlyList<LogEntry>> QueryAsync(LogSource source, LogFilter filter, Action<string> onFailure, CancellationToken cancel = default);
}
