namespace MindAttic.Log.Reader.Services;

/// <summary>The only shapes the Reader's host sends to its WebView page (M.LOGS-T73). A
/// <see cref="LogSource"/> keeps where its store lives in <see cref="LogSource.Path"/>, which for SQL
/// Server is the whole connection string, password included; the page gets an opaque key and a label
/// instead and asks for a query by that key, so no connection string, file path the page could
/// rewrite, or setting it has no use for ever reaches page script.</summary>
public static class ReaderPage
{
    /// <summary>One app in one store as the page sees it: <see cref="Key"/> is the id the page sends
    /// back, <see cref="Label"/> says where the logs live without credentials.</summary>
    public sealed record Source(string Key, string Store, string AppId, string Label);

    /// <summary>The key of the "every app" choice, which searches all discovered sources at once
    /// (M.LOGS-T60); never a real source's key, since those are app ids.</summary>
    public const string EveryAppKey = "*";

    /// <summary>The settings the page reads: only the app to re-select at start.</summary>
    public sealed record Settings(string? LastAppId);

    /// <summary>Projects discovered sources for the page and returns the host-side lookup from key
    /// to source; the first source wins when two share a key.</summary>
    public static (IReadOnlyList<Source> Page, IReadOnlyDictionary<string, LogSource> ByKey) Project(IEnumerable<LogSource> sources)
    {
        var byKey = new Dictionary<string, LogSource>(StringComparer.Ordinal);
        var page = new List<Source>();
        foreach (var source in sources)
        {
            if (!byKey.TryAdd(source.Key, source)) continue;
            // A SQLite source's Path is a local file under the Logging bucket, safe to show; a source
            // of any other store is described only by its Label.
            var label = source.Label
                ?? (string.Equals(source.Store, Stores.SqliteLogStore.StoreName, StringComparison.OrdinalIgnoreCase) ? source.Path : source.Store);
            page.Add(new Source(source.Key, source.Store, source.AppId, label));
        }
        if (page.Count > 0)
            page.Insert(0, new Source(EveryAppKey, "all", "(every app)", $"{page.Count} app logs in every store"));
        return (page, byKey);
    }

    public static Settings For(ReaderSettings settings) => new(settings.LastAppId);
}
