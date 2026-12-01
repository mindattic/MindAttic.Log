namespace MindAttic.Log.Models;

/// <summary>
/// The stored <c>Level</c> column. Its values follow Serilog's <c>LogEventLevel</c> order, but every
/// conversion goes through <see cref="LogSeverityMap"/>, never a cast (M.LOGS-T67).
/// </summary>
public enum LogSeverity
{
    Verbose = 0,
    Debug = 1,
    Information = 2,
    Warning = 3,
    Error = 4,
    Fatal = 5,
}
