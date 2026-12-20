using MindAttic.Log.Reader.Contract;
using MindAttic.Log.Reader.Services;
using MindAttic.Log.Reader.UiHost;
using MindAttic.Components.Electron.Host;
using MindAttic.Vault.Configuration;
using MindAttic.Vault.DependencyInjection;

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
app.Services.GetRequiredService<ReaderSettingsStore>().LoadOrSeed();
app.MapElectronHost();
app.Run();
