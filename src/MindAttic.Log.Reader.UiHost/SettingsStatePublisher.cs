using MindAttic.Components.Electron.Host;
using MindAttic.Log.Reader.Contract;
using MindAttic.Log.Reader.Services;

namespace MindAttic.Log.Reader.UiHost;

/// <summary>Publishes the logreader.settings state path at start and after the app shown at start changes (the
/// WPF reader posted onSettings once, on ready).</summary>
public sealed class SettingsStatePublisher(IElectronState state, ReaderSession session) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        Publish();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    public void Publish() =>
        state.Set(MindAtticLogReaderStatePaths.LogreaderSettings, new LogreaderSettingsState(session.Settings().LastAppId));
}
