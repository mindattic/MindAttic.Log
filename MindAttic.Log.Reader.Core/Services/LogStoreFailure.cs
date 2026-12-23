namespace MindAttic.Log.Reader.Services;

/// <summary>A log store that could not be read, or only in part (M.LOGS-T136), so its missing rows never look like an
/// empty log. <see cref="Source"/> names it (a <see cref="LogSource.Key"/> when its app is known) and
/// <see cref="Label"/> says where it lives, without credentials; <see cref="Message"/> is why.</summary>
public sealed record LogStoreFailure(string Source, string Label, string Message);
