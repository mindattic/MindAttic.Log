using MindAttic.Log.Reader.Contract;
using MindAttic.Log.Reader.Services;
using MindAttic.Log.Reader.UiHost;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Configuration;
using MindAttic.Vault.DependencyInjection;
using MindAttic.Vault.Settings.Manifest;

// The Electron app records this process's output in MindAttic.Log, so these lines show where a slow start spent its time
// (M.LOGS-T134). No line at all means the process never reached Main: loading the exe, e.g. an antivirus scan of it.
static void Mark(string step)
{
    using var self = System.Diagnostics.Process.GetCurrentProcess();
    Console.WriteLine($"UiHost startup: {step} {(DateTime.Now - self.StartTime).TotalSeconds:F1} s after process start.");
}

// Headless, as in the WPF Reader (M.LOGS-T130): seed the settings, write the manifest and exit. It stays ahead of the
// builder, so the switch neither starts Kestrel nor takes over a running UiHost.
if (SettingsManifestCommand.TryRun<ReaderSettings>(args)) return;

Mark("Main entered");
var builder = WebApplication.CreateBuilder(args);
builder.AddElectronHost(host => host.SingleInstance = true);
builder.Configuration.AddMindAtticVaultFiles();
builder.Services
    .AddMindAtticVault(builder.Configuration)
    .AddVaultAppSettings<ReaderSettings>(ReaderSettings.AppId)
    .AddSingleton<ReaderSettingsStore>()
    .AddSingleton(sp => new LogQueryService(sp.GetRequiredService<ReaderSettingsStore>(), sp.GetService<ILogger<LogQueryService>>()))
    .AddSingleton<ReaderSession>()
    .AddSingleton<SettingsStatePublisher>()
    .AddHostedService(sp => sp.GetRequiredService<SettingsStatePublisher>());
builder.AddContract<IMindAtticLogReaderMethods, AppMethods>();

var app = builder.Build();
Mark("host built");
app.Services.GetRequiredService<ReaderSettingsStore>().LoadOrSeed();
Mark("settings loaded");
app.MapElectronHost();
app.Run();
