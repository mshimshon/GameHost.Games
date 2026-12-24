using GameHost.Games.Lib.Installation;
using GameHost.Games.Lib.Installation.Payloads.Responses;
using GameHost.Games.Lib.Steam;
using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;

namespace GameHost.Games.ProjectZomboid.Console.Services;

internal class ServerInstallationService : IServerInstallation
{
    private readonly ISteamInstallation _steamInstallation;
    private readonly ISteamCommand _steamCommand;
    private readonly IDistroDependencyFileService _distroDependencyFileService;
    private readonly IPluginSystemLocation _pluginSystemLocation;
    private readonly ILinuxSystemdBuilderService _linuxSystemdBuilderService;
    private readonly ILinuxCommand _linuxCommand;
    private readonly IPluginUserLocation _pluginUserLocation;
    public ServerInstallationService(ISteamInstallation steamInstallation,
        ISteamCommand steamCommand,
        IDistroDependencyFileService distroDependencyFileService,
        IPluginLocation pluginLocation,
        ILinuxSystemdBuilderService linuxSystemdBuilderService, ILinuxCommand linuxCommand)
    {
        _steamInstallation = steamInstallation;
        _steamCommand = steamCommand;
        _distroDependencyFileService = distroDependencyFileService;
        _pluginSystemLocation = pluginLocation;
        _linuxSystemdBuilderService = linuxSystemdBuilderService;
        _linuxCommand = linuxCommand;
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
        var logPath = Pathf.Combine(Pathf.DirectorySeparatorChar, "tmp", "gamehost", "logs", $"pzserver.log");
        var logDir = _pluginUserLocation.GetUserConfigBase(InstallationInfo.PLUGIN_MODULE_NAME, ["logs"]);
        var gameVersion = await _linuxCommand
            .BuildCommand(""""v=$(sed -n 's/.*version=\([^[:space:]]*\).*/\1/p' '"""" + logPath + """"' 2>/dev/null | head -1); echo "${v:-NF}" """")
            .PatchInStdOutAsPayload()
            .AutoCleanConsoleStream()
            .ExitCodeFailsWithCoded("FailedToCheckProjectZomboidVersion", "Failed to read Project Zomboid version from log.")
            .ExecPayloadAsync<string>(ct);
        if (gameVersion.Equals("NF", StringComparison.OrdinalIgnoreCase))
            gameVersion = await _linuxCommand
                .BuildCommand(""""f=$(ls -1t '"""" + logDir + """"'/pzserver-[0-9]*.log 2>/dev/null | head -1); v=$([ -n "$f" ] && sed -n 's/.*version=\([^[:space:]]*\).*/\1/p' "$f" 2>/dev/null | head -1); echo "${v:-NF}" """")
                .PatchInStdOutAsPayload()
                .AutoCleanConsoleStream()
                .ExitCodeFailsWithCoded("FailedToCheckProjectZomboidVersion", "Failed to read Project Zomboid version from archived logs.")
                .ExecPayloadAsync<string>(ct);
        VersionResponse? payload = new($"{gameVersion} (from Last Active)");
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
            .OverrideServiceName(BaseInfo.SERVICE_ID)
            .SaveAsync(ct);

    }
    public Task PostInstallAsync(CancellationToken ct = default) => Task.CompletedTask;
    public Task UpdateAsync(Func<string, CancellationToken, Task> updateProgressStatus, CancellationToken ct = default)
        => InstallAsync(updateProgressStatus, ct);
}
