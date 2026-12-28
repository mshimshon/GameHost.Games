using GameHost.Games.Lib.Common.Extensions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using System.Diagnostics;

namespace GameHost.Games.Lib.Steam.Engine;

internal class SteamInstallation : ISteamInstallation
{
    private readonly ILinuxCommand _linuxCommand;
    private readonly IPluginUserLocation _pluginUserLocation;
    private readonly Uri _url = new("https://steamcdn-a.akamaihd.net/client/installer/steamcmd_linux.tar.gz");
    private readonly string _downloadTarget;
    private readonly string _installTarget;
    private readonly string _steamBin;

    public SteamInstallation(ILinuxCommand linuxCommand, IPluginLocation pluginLocation)
    {
        _linuxCommand = linuxCommand;

        _pluginUserLocation = pluginLocation;
        _downloadTarget = Pathf.CombineReadyFile(_pluginUserLocation.GetUserDownloadBase("steam", SteamInfo.USERNAME), "steamcmd.tar.gz");
        _installTarget = Pathf.CombineReady(_pluginUserLocation.GetUserBashBase("steam", SteamInfo.USERNAME));
        _steamBin = Pathf.Combine(_installTarget, "steamcmd.sh");

    }

    public Task<bool> CheckSteamInstallationAsync(CancellationToken ct = default)
    {
        string steamScript = Pathf.CombineReadyFile(_installTarget, "steamcmd.sh");
        bool found = File.Exists(steamScript);
        return Task.FromResult(found);
    }

    public async Task InstallSteamAsync(CancellationToken ct = default)
    {
        await DownloadSteamAsync(ct);
        await ArchiveUtilityExt.ExtractTo(_downloadTarget, _installTarget, ArchiveType.TarGz);

        await _linuxCommand.FixPermissions(SteamInfo.USERNAME, "ug+rwX", $"{Pathf.Combine(Pathf.DirectorySeparatorChar, "home", SteamInfo.USERNAME)}", true)
            .ExitCodeFailsWithCoded("SetOwnershipFailed", "Failed to set ownership of the steam folder.")
            .ExecAsync(ct);

        await _linuxCommand
            .BuildCommand($"{_steamBin} +quit")
            .OrCommand("[ $? -eq 7 ]") // first run the self updater can return exit 7.
            .SetWorkingDir(_installTarget)
            .AsUser(SteamInfo.USERNAME)
            .ExitCodeFailsWithCoded("FailedToInitializeSteamCmd", "Failed to initialize steam cmd.")
            .ExecAsync(ct);


    }

    private async Task DownloadSteamAsync(CancellationToken ct = default)
    {
        using (var httpClient = new HttpClient())
        {
            using (Stream downloadStream = await httpClient.GetStreamAsync(_url))
            using (var fileStream = new FileStream(_downloadTarget, FileMode.Create, FileAccess.Write, FileShare.None))
                await downloadStream.CopyToAsync(fileStream);

        }
        await _linuxCommand.FixPermissions(SteamInfo.USERNAME, "ug+rwX", $"{_downloadTarget}", false)
            .ExitCodeFailsWithCoded("SetOwnershipFailed", "Failed to set ownership of the steam folder.")
            .ExecAsync(ct);
    }
}
