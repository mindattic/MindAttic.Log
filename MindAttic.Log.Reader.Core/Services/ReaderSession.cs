using MindAttic.Log.Models;

namespace MindAttic.Log.Reader.Services;

/// <summary>What the Reader's page asks of its host, whatever hosts it (the WPF WebView2 window or the Electron
/// UiHost): the app list, the app shown at start and queries by source key. The page only ever names a source by
/// the key <see cref="ListApps"/> gave it; where the store lives never comes from page script (M.LOGS-T73).</summary>
public sealed class ReaderSession(LogQueryService queryService, ReaderSettingsStore settingsStore)
{
    private IReadOnlyDictionary<string, LogSource> sourcesByKey = new Dictionary<string, LogSource>();

    /// <summary>Every app in every store as the page sees it, '(every app)' first; remembers the keys for
    /// <see cref="QueryAsync"/>. A store whose apps can't be listed is reported to <paramref name="onFailure"/>.</summary>
    public IReadOnlyList<ReaderPage.Source> ListApps(Action<LogStoreFailure>? onFailure = null)
    {
        var (page, byKey) = ReaderPage.Project(queryService.DiscoverApps(onFailure));
        sourcesByKey = byKey;
        return page;
    }

    public ReaderPage.Settings Settings() => ReaderPage.For(settingsStore.Load());

    /// <summary>Saves the app shown at start.</summary>
    public void SelectApp(string key)
    {
        var settings = settingsStore.Load();
        settings.LastAppId = key;
        settingsStore.Save(settings);
    }

    /// <summary>The entries the filter keeps in one source, or in every source for
    /// <see cref="ReaderPage.EveryAppKey"/> (M.LOGS-T60), and their errors grouped into issues. A source that can't be
    /// read is reported to <paramref name="onFailure"/>; the others' entries still come back (M.LOGS-T136).</summary>
    /// <exception cref="InvalidOperationException">The key is not one <see cref="ListApps"/> gave.</exception>
    public async Task<(IReadOnlyList<LogEntry> Entries, IReadOnlyList<LogIssue> Issues)> QueryAsync(
        string key, LogFilter filter, CancellationToken cancel = default, Action<LogStoreFailure>? onFailure = null)
    {
        var known = sourcesByKey;
        LogSource? source = null;
        if (key != ReaderPage.EveryAppKey && !known.TryGetValue(key, out source))
            throw new InvalidOperationException($"Unknown source '{key}'.");

        var entries = source is null
            ? await queryService.SearchAsync(known.Values, filter, cancel, onFailure)
            : await queryService.QueryAsync(source, filter, cancel, onFailure);
        return (entries, LogIssues.Group(entries));
    }
}
