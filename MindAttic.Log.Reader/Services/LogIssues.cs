using MindAttic.Log.Models;

namespace MindAttic.Log.Reader.Services;

/// <summary>One failure seen once or many times, in one app or many (M.LOGS-T60): every Error or
/// Fatal entry with the same shape (its message template, or its message when it has none, plus the
/// first line of its exception) is one issue.</summary>
public sealed record LogIssue(
    string Shape,
    LogSeverity Level,
    int Count,
    IReadOnlyList<string> Applications,
    DateTime FirstSeenUtc,
    DateTime LastSeenUtc,
    string SampleMessage);

/// <summary>Groups search results into <see cref="LogIssue"/>s, most frequent first.</summary>
public static class LogIssues
{
    public static IReadOnlyList<LogIssue> Group(IEnumerable<LogEntry> entries) =>
        entries
            .Where(e => e.Level >= LogSeverity.Error)
            .GroupBy(ShapeOf, StringComparer.Ordinal)
            .Select(g => new LogIssue(
                g.Key,
                g.Max(e => e.Level),
                g.Count(),
                g.Select(e => e.Application).Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList(),
                g.Min(e => e.TimestampUtc),
                g.Max(e => e.TimestampUtc),
                g.MaxBy(e => e.TimestampUtc)!.Message))
            .OrderByDescending(i => i.Count)
            .ThenByDescending(i => i.LastSeenUtc)
            .ToList();

    /// <summary>What makes two failures the same: the template (so different values in the same
    /// call site count once) and the exception's first line (its type and message).</summary>
    public static string ShapeOf(LogEntry entry)
    {
        var text = string.IsNullOrWhiteSpace(entry.MessageTemplate) ? entry.Message : entry.MessageTemplate;
        var exception = entry.Exception is { Length: > 0 } ex ? ex.Split('\n', 2)[0].Trim() : null;
        return exception is null ? text.Trim() : $"{text.Trim()} | {exception}";
    }
}
