namespace GameHost.Games.Lib.Steam;

public interface ISteamCommand
{

    bool UseMasterVdf { get; }
    Task DownloadWorkshopItemAsync(string appid, string workshopId, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default);
    Task<bool> IsUpdateAvailableAsync(string appid, CancellationToken ct = default);
    Task<string?> IsAppInstalledAsync(string appid, CancellationToken ct = default);
    Task InstallAppAsync(string appid, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default);
    Task InstallAppAsync(string appid, string beta, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default);
    Task InstallAppAsync(string appid, string beta, string betaPassword, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default);
    Task UninstallAppAsync(string appid, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default);
    Task UpdateAppAsync(string appid, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default);
    Task<string[]> GetBranchesAsync(string appid, CancellationToken ct = default);
    Task LoginAsync(CancellationToken ct = default);
    Task LoginAsync(string username, string password, string? steamGuard, CancellationToken ct = default);
    Task LogoutAndPurgeAsync(CancellationToken ct = default);
}
