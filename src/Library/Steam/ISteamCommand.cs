namespace GameHost.Games.Lib.Steam;

public interface ISteamCommand
{

    bool UseMasterVdf { get; }
    Task DownloadWorkshopItemAsync(string appid, string workshopId, CancellationToken ct = default);
    Task GetLicenseAppAsync(string appid, CancellationToken ct = default) => throw new NotImplementedException();
    Task InstallAppAsync(string appid, bool validate, bool anonymous, CancellationToken ct = default);
    Task InstallAppAsync(string appid, string beta, bool validate, bool anonymous, CancellationToken ct = default);
    Task InstallAppAsync(string appid, string beta, string betaPassword, bool validate, bool anonymous, CancellationToken ct = default);
    Task LoginAsync(CancellationToken ct = default);
    Task LoginAsync(string username, string password, string? steamGuard, CancellationToken ct = default);
    Task UpdateAppAsync(string appid, CancellationToken ct = default);
    Task LogoutAndPurgeAsync(CancellationToken ct = default);
}
