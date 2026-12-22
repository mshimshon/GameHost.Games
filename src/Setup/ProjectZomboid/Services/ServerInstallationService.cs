using GameHost.Games.Lib.Installation;
using GameHost.Games.Lib.Installation.Payloads.Responses;
using GameHost.Games.Lib.LinuxGameServerManager;
using GameHost.Games.Lib.Steam;
using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;

namespace GameHost.Games.ProjectZomboid.Console.Services;

internal class ServerInstallationService : IServerInstallation
{
    private readonly ISteamInstallation _steamInstallation;
    private readonly ISteamCommand _steamCommand;
    private readonly IDistroDependencyFileService _distroDependencyFileService;
    private readonly IPluginSystemLocation _pluginSystemLocation;
    private readonly ILinuxSystemdBuilderService _linuxSystemdBuilderService;
    private readonly IPluginUserLocation _pluginUserLocation;
    public ServerInstallationService(ISteamInstallation steamInstallation,
        ISteamCommand steamCommand,
        IDistroDependencyFileService distroDependencyFileService,
        IPluginLocation pluginLocation,
        ILinuxSystemdBuilderService linuxSystemdBuilderService)
    {
        _steamInstallation = steamInstallation;
        _steamCommand = steamCommand;
        _distroDependencyFileService = distroDependencyFileService;
        _pluginSystemLocation = pluginLocation;
        _linuxSystemdBuilderService = linuxSystemdBuilderService;
        _pluginUserLocation = pluginLocation;
        _pluginUserLocation.SetUsername(BaseInfo.USERNAME);
    }

    public async Task<ServerUpdateResponse?> CheckUpdateAsync(CancellationToken ct = default)
    {
        var result = await _steamCommand.IsUpdateAvailableAsync(BaseInfo.STEAM_APPID, ct);
        return new ServerUpdateResponse()
        {
            IsUpdateAvailable = result
        };
    }

    public Task<ServerIdentityResponse> GetServerIdentityAsync(CancellationToken ct = default)
        => Task.FromResult(new ServerIdentityResponse()
        {
            DisplayName = BaseInfo.SERVER_NAME,
            Id = BaseInfo.SERVER_ID
        });

    public async Task<VersionResponse?> GetVersionAsync(CancellationToken ct = default)
    {
        var result = await _steamCommand.IsAppInstalledAsync(BaseInfo.STEAM_APPID, ct);
        VersionResponse? payload = default;
        if (result != default)
            payload = new(result);
        return payload;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await _steamInstallation.InstallSteamAsync(ct);
    }

    public async Task InstallAsync(Func<string, CancellationToken, Task> updateProgressStatus, CancellationToken ct = default)
    {
        await _distroDependencyFileService.DownloadOfficialDistroDependencyFile(ct);
        await _distroDependencyFileService.InstallDependenciesAsync(BaseInfo.SERVER_ID, updateProgressStatus, ct);
        bool hasSteamCmd = await _steamInstallation.CheckSteamInstallationAsync();
        if (!hasSteamCmd)
            await _steamInstallation.InstallSteamAsync(ct);
        await _steamCommand.InstallAppAsync(BaseInfo.STEAM_APPID, true, true, updateProgressStatus, ct);
    }

    public async Task InstallServiceAsync(CancellationToken ct = default)
    {
        string runner = Pathf.Combine(SteamInfo.SteamAppCommon, "'Project Zomboid Dedicated Server'", "start-server.sh");
        await _linuxSystemdBuilderService
            .SetBinary(runner)
            .OverrideServiceName("projectzomboid")
            .SaveAsync(ct);

    }
    public Task PostInstallAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task UpdateAsync(Func<string, CancellationToken, Task> updateProgressStatus, CancellationToken ct = default)
        => InstallAsync(updateProgressStatus, ct);
}
