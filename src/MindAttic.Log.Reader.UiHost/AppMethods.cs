using System.Globalization;
using MindAttic.Components.Electron.Host;
using MindAttic.Log.Models;
using MindAttic.Log.Reader.Contract;
using MindAttic.Log.Reader.Services;

namespace MindAttic.Log.Reader.UiHost;

/// <summary>The contract's methods (contract.ts in the Electron app) over <see cref="ReaderSession"/>; an unknown
/// source or a bad time is the call's error (the WPF reader posted onError); a store that can't be read is in the result's failures.</summary>
public sealed class AppMethods(ReaderSession session, SettingsStatePublisher settingsState) : IMindAtticLogReaderMethods
{
    public async Task<LogreaderAppsListResult> LogreaderAppsListAsync(LogreaderAppsListParams parameters, CancellationToken cancellationToken)
    {
        var failures = new List<LogStoreFailure>();
        var sources = await Task.Run(() => session.ListApps(failures.Add), cancellationToken);
        return new LogreaderAppsListResult(sources.Select(s => new LogreaderAppsListResultSourcesItem(s.Key, s.Store, s.AppId, s.Label)).ToList(),
            failures.Select(ToFailure).ToList());
    }

    public Task<LogreaderAppSelectResult> LogreaderAppSelectAsync(LogreaderAppSelectParams parameters, CancellationToken cancellationToken)
    {
        session.SelectApp(parameters.Key);
        settingsState.Publish();
        return Task.FromResult(new LogreaderAppSelectResult());
    }

    public async Task<LogreaderLogsQueryResult> LogreaderLogsQueryAsync(LogreaderLogsQueryParams parameters, CancellationToken cancellationToken)
    {
        try
        {
            var failures = new List<LogStoreFailure>();
            var (entries, issues) = await session.QueryAsync(parameters.SourceKey, ToFilter(parameters.Filter), cancellationToken, failures.Add);
            return new LogreaderLogsQueryResult(entries.Select(ToEntry).ToList(), issues.Select(ToIssue).ToList(),
                failures.Select(ToFailure).ToList());
        }
        catch (Exception ex) when (ex is InvalidOperationException or FormatException)
        {
            throw new HostMethodException(JsonRpcErrorCodes.InvalidParams, ex.Message);
        }
    }

    // The generator names the shape both results share after the first method that uses it.
    private static LogreaderAppsListResultFailuresItem ToFailure(LogStoreFailure f) => new(f.Source, f.Label, f.Message);

    private static LogFilter ToFilter(LogreaderLogsQueryParamsFilter? filter)
    {
        var result = new LogFilter();
        if (filter is null) return result;
        result.SinceUtc = ParseUtc(filter.SinceUtc);
        result.UntilUtc = ParseUtc(filter.UntilUtc);
        result.MinLevel = (int?)filter.MinLevel;
        result.Application = filter.Application;
        result.Category = filter.Category;
        result.SearchText = filter.SearchText;
        if (filter.MaxResults is { } max) result.MaxResults = (int)max;
        return result;
    }

    private static DateTime? ParseUtc(string? text) =>
        string.IsNullOrWhiteSpace(text)
            ? null
            : DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

    private static LogreaderLogsQueryResultEntriesItem ToEntry(LogEntry e) => new(
        e.Id, Iso(e.TimestampUtc), (long)e.Level, e.Application, e.Category, e.Message, e.MessageTemplate,
        e.Exception, e.PropertiesJson, e.CorrelationId, e.MachineName);

    private static LogreaderLogsQueryResultIssuesItem ToIssue(LogIssue i) => new(
        i.Shape, (long)i.Level, i.Count, i.Applications, Iso(i.FirstSeenUtc), Iso(i.LastSeenUtc), i.SampleMessage);

    private static string Iso(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).ToString("O", CultureInfo.InvariantCulture);
}
