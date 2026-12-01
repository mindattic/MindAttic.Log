using System.Text.Json;
using Serilog.Events;

namespace MindAttic.Log.Sinks;

/// <summary>How a Serilog <see cref="LogEvent"/> maps onto the <see cref="Schema.LogSchema"/> columns,
/// shared by every store's sink so a row reads the same whichever store wrote it.</summary>
internal static class LogEventFields
{
    public static string? SourceContextOf(LogEvent evt) =>
        evt.Properties.TryGetValue("SourceContext", out var value) && value is ScalarValue { Value: string s } ? s : null;

    public static string? CorrelationIdOf(LogEvent evt) =>
        evt.Properties.TryGetValue("CorrelationId", out var value) && value is ScalarValue { Value: string s } ? s : null;

    public static string? PropertiesOf(LogEvent evt)
    {
        var extra = evt.Properties
            .Where(p => p.Key is not ("SourceContext" or "CorrelationId"))
            .ToDictionary(p => p.Key, p => p.Value.ToString());
        return extra.Count == 0 ? null : JsonSerializer.Serialize(extra);
    }
}
