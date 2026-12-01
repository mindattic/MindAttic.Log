using Microsoft.Extensions.Logging;
using Serilog.Events;

namespace MindAttic.Log.Models;

/// <summary>The one severity mapping (M.LOGS-T67): <see cref="LogSeverity"/> to and from Serilog's
/// <see cref="LogEventLevel"/>, and to Microsoft's <see cref="LogLevel"/> for the provider filter. A
/// value outside the enum maps to Information in every direction.</summary>
internal static class LogSeverityMap
{
    public static LogEventLevel ToSerilog(LogSeverity severity) => severity switch
    {
        LogSeverity.Verbose => LogEventLevel.Verbose,
        LogSeverity.Debug => LogEventLevel.Debug,
        LogSeverity.Information => LogEventLevel.Information,
        LogSeverity.Warning => LogEventLevel.Warning,
        LogSeverity.Error => LogEventLevel.Error,
        LogSeverity.Fatal => LogEventLevel.Fatal,
        _ => LogEventLevel.Information,
    };

    public static LogSeverity FromSerilog(LogEventLevel level) => level switch
    {
        LogEventLevel.Verbose => LogSeverity.Verbose,
        LogEventLevel.Debug => LogSeverity.Debug,
        LogEventLevel.Information => LogSeverity.Information,
        LogEventLevel.Warning => LogSeverity.Warning,
        LogEventLevel.Error => LogSeverity.Error,
        LogEventLevel.Fatal => LogSeverity.Fatal,
        _ => LogSeverity.Information,
    };

    public static LogLevel ToMicrosoft(LogSeverity severity) => severity switch
    {
        LogSeverity.Verbose => LogLevel.Trace,
        LogSeverity.Debug => LogLevel.Debug,
        LogSeverity.Information => LogLevel.Information,
        LogSeverity.Warning => LogLevel.Warning,
        LogSeverity.Error => LogLevel.Error,
        LogSeverity.Fatal => LogLevel.Critical,
        _ => LogLevel.Information,
    };
}
