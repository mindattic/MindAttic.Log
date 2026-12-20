using MindAttic.Vault.Settings.Manifest;

namespace MindAttic.Log.Reader.Services;

/// <summary>Roaming at <c>%APPDATA%\MindAttic\MindAttic.Log.Reader\settings.json</c>; edited in MindAttic.Vault.Desktop.</summary>
[SettingsApp(AppId, "MindAttic.Log", Icon = "log", Description = "Viewer for every MindAttic app's log database.")]
public sealed class ReaderSettings
{
    public const string AppId = "MindAttic.Log.Reader";

    /// <summary>App id (Vault <c>Logging</c> bucket subfolder name) last viewed, so the Reader can
    /// re-select it on the next launch instead of defaulting to nothing.</summary>
    [Setting("App shown at start", Group = "General", Order = 1,
        Help = "The Reader opens this app's log when it starts (a folder name under the Logging bucket, e.g. Prose). It updates to the last app you viewed.")]
    public string? LastAppId { get; set; }

    /// <summary>SQL Server connection strings, one per line, whose shared <c>MindAttic.Log</c>
    /// databases the Reader lists apps from alongside the SQLite files (M.LOGS-T31).</summary>
    [Setting("SQL Server log databases", Group = "General", Order = 2,
        Help = "One connection string per line, e.g. Server=localhost;Integrated Security=true;TrustServerCertificate=true. The database defaults to MindAttic.Log. Every app logging there shows in the app list. Leave empty to read only the SQLite files.")]
    [Multiline]
    public string? SqlServerDatabases { get; set; }

    /// <summary>How long the every-app search gives each app's store before it keeps the newest
    /// matches found so far and moves on (M.LOGS-T127).</summary>
    [Setting("Every-app search seconds per app", Group = "General", Order = 3,
        Help = "When searching every app, each app's log gets this many seconds; a big log that is still searching then shows the newest matches it found. Higher finds more in big logs but answers slower.")]
    public int SearchSecondsPerApp { get; set; } = 5;
}
