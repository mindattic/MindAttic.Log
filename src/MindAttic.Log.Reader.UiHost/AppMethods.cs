using MindAttic.Log.Reader.Contract;

namespace MindAttic.Log.Reader.UiHost;

/// <summary>The contract's methods (contract.ts in the Electron app); the bodies come with the UiHost feature (M.LOGS-T94).</summary>
public sealed class AppMethods : IMindAtticLogReaderMethods
{
    public Task<LogreaderAppsListResult> LogreaderAppsListAsync(LogreaderAppsListParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<LogreaderAppSelectResult> LogreaderAppSelectAsync(LogreaderAppSelectParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();

    public Task<LogreaderLogsQueryResult> LogreaderLogsQueryAsync(LogreaderLogsQueryParams parameters, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
