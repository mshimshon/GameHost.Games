using GameHost.Games.Lib.Common;
using GameHost.Games.Lib.Common.Extensions;
using GameHost.Games.Lib.Steam.Engine.Exceptions;
using GameHost.Games.Lib.Steam.Extensions;
using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Utils.Abstraction.Logging;
using LunaticPanel.Core.Utils.LinuxCommand;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GameHost.Games.Lib.Steam.Engine;

internal class SteamCommand : ISteamCommand
{
    private IPluginSystemLocation _pluginSystemLocation;
    private readonly ILinuxCommand _linuxCommand;
    private readonly IAtomicFileSystem _atomicFileSystem;
    private IPluginUserLocation _pluginUserLocation;
    private readonly string _persistentCredentialFile;
    private readonly string _installTarget;
    private readonly string _steamBin;
    private readonly string? _cachedSystemUsername;
    private readonly string? _cachedSystemConfigVdf;

    public bool UseMasterVdf => _cachedSystemUsername != default && _cachedSystemConfigVdf != default;

    public SteamCommand(IPluginLocation pluginLocation, ILinuxCommand linuxCommand, IAtomicFileSystem atomicFileSystem)
    {
        _pluginSystemLocation = pluginLocation;
        _linuxCommand = linuxCommand;
        _atomicFileSystem = atomicFileSystem;
        _pluginUserLocation = pluginLocation;
        _persistentCredentialFile = Pathf.CombineReadyFile(_pluginSystemLocation.GetConfigBase("steam"), "steam_user.txt");
        _installTarget = Pathf.Combine(_pluginUserLocation.GetUserBashBase("steam", SteamInfo.USERNAME));
        _steamBin = Pathf.Combine(_installTarget, "steamcmd.sh");
        _cachedSystemUsername = Environment.GetEnvironmentVariable("GMH_STEAM_SYSTEM_USER");
        _cachedSystemConfigVdf = Environment.GetEnvironmentVariable("GMH_STEAM_SYSTEM_MASTER_VDF");
    }

    internal async Task UpdateCredentialFileAsync(string username, CancellationToken ct = default)
    {
        var user64 = Encoding.UTF8.GetBytes(username);
        await _atomicFileSystem.WriteAtomicAsync(_persistentCredentialFile, Convert.ToBase64String(user64), ct, "root:root", "0600");
    }
    internal async Task<CredentialModel> ReadCachedCredentialAsync(CancellationToken ct = default)
    {
        if (_cachedSystemUsername != default && _cachedSystemConfigVdf != default)
        {
            string localBase = Pathf.CombineReady(SteamInfo.SteamConfig);
            string localConfigVdf = Pathf.Combine(localBase, "config.vdf");
            string localLoginVdf = Pathf.Combine(localBase, "loginusers.vdf");
            string configVdf = Pathf.Combine(_cachedSystemConfigVdf, "config.vdf");
            string loginVdf = Pathf.Combine(_cachedSystemConfigVdf, "loginusers.vdf");
            File.Copy(configVdf, localConfigVdf);
            File.Copy(loginVdf, localLoginVdf);
            return new CredentialModel() { Username = _cachedSystemUsername };
        }

        if (!File.Exists(_persistentCredentialFile))
            throw new NoCachedCredentialsException();
        string content = await File.ReadAllTextAsync(_persistentCredentialFile, ct);
        content = content.ClearNewLines();
        if (string.IsNullOrEmpty(content))
            throw new NoCachedCredentialsException();

        try
        {
            byte[] decodedUsernameBytes = Convert.FromBase64String(content);
            string username = Encoding.UTF8.GetString(decodedUsernameBytes);
            return new()
            {
                Username = username
            };
        }
        catch (System.Exception ex)
        {
            CrazyReportConsole.ReportErrorException(ex.Message, ex);
            File.Delete(_persistentCredentialFile); // Clear Credential
            throw new NoCachedCredentialsException();
        }
    }
    internal async Task<bool> HasValidCredCacheAsync(CancellationToken ct = default)
    {
        try
        {
            await ReadCachedCredentialAsync(ct);
            return true;
        }
        catch (System.Exception ex)
        {
            return false;
        }
    }

    public async Task DownloadWorkshopItemAsync(string appid, string workshopId, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default)
    {
        await _linuxCommand
         .BuildCommand($"{_steamBin} +workshop_download_item {appid} {workshopId} +quit")
         .AsUser(SteamInfo.USERNAME)
         .AutoCleanConsoleStream()
         .ExitCodeFailsWithCoded("SteamWorkshopItemDownloadFailed", $"Failed to install workshop item {workshopId} for app {appid} using steamcmd.")
         .ExecAsync(ct);
    }

    public async Task UninstallAppAsync(string appid, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default)
    {
        var command = CommandBuilder
        .Create(_steamBin)
        .AppUninstall(appid)
        .Quit();
        if (!anonymous)
        {
            var cred = await ReadCachedCredentialAsync(ct);
            command.Login(cred.Username);
        }
        else
        {
            command.Login();
        }
        await _linuxCommand
            .BuildCommand($"{command.Compile()} ")
            .AsUser(SteamInfo.USERNAME)
            .AutoCleanConsoleStream()
            .ReadConsoleStandardOutput((line) => SteamCmdOutputProcessorExt.InstallProgressProcessor(line, ct, progressStatus))
            .ExitCodeFailsWithCoded("SteamInstallFailed", $"Failed to install the app {appid} using steamcmd.")
            .ExecAsync(ct);
    }

    public async Task InstallAppAsync(string appid, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default)
    {
        var command = CommandBuilder
        .Create(_steamBin)
        .AppUpdate(appid, validate)
        .Quit();
        if (!anonymous)
        {
            var cred = await ReadCachedCredentialAsync(ct);
            command.Login(cred.Username);
        }
        else
        {
            command.Login();
        }
        await GetBranchesAsync(appid, ct); // Update Branches in GameInfo
        await _linuxCommand
            .BuildCommand($"{command.Compile()} ")
            .AsUser(SteamInfo.USERNAME)
            .AutoCleanConsoleStream()
            .ReadConsoleStandardOutput((line) => SteamCmdOutputProcessorExt.InstallProgressProcessor(line, ct, progressStatus))
            .ExitCodeFailsWithCoded("SteamInstallFailed", $"Failed to install the app {appid} using steamcmd.")
            .ExecAsync(ct);


    }

    public async Task InstallAppAsync(string appid, string beta, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default)
    {
        var command = CommandBuilder
        .Create(_steamBin)
        .AppUpdate(appid, beta, validate)
        .Login()
        .Quit();
        if (!anonymous)
        {
            var cred = await ReadCachedCredentialAsync(ct);
            command.Login(cred.Username);
        }

        await GetBranchesAsync(appid, ct); // Update Branches in GameInfo
        await _linuxCommand
            .BuildCommand($"{command.Compile()} ")
            .AsUser(SteamInfo.USERNAME)
            .AutoCleanConsoleStream()
            .ReadConsoleStandardOutput((line) => SteamCmdOutputProcessorExt.InstallProgressProcessor(line, ct, progressStatus))
            .ExitCodeFailsWithCoded("SteamInstallFailed", $"Failed to install the app {appid} using steamcmd.")
            .ExecAsync(ct);
    }

    public async Task InstallAppAsync(string appid, string beta, string betaPassword, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default)
    {

        var command = CommandBuilder
        .Create(_steamBin)
        .AppUpdate(appid, beta, betaPassword, validate)
        .Quit();
        if (!anonymous)
        {
            var cred = await ReadCachedCredentialAsync(ct);
            command.Login(cred.Username);
        }

        await GetBranchesAsync(appid, ct); // Update Branches in GameInfo
        await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExitCodeFailsWithCoded("SteamInstallFailed", $"Failed to install the app {appid} using steamcmd.")
        .ExecAsync(ct);
    }

    /*
        steamcmd.sh[466]: Starting  /home/lgsm/lunaticpanel/plugins/gamehost/bash/steam/linux32/steamcmd
        Redirecting stderr to '/home/lgsm/Steam/logs/stderr.txt'
        Logging directory: '/home/lgsm/Steam/logs'
        [  0%] Checking for available updates...
        [----] Verifying installation...
        Steam Console Client (c) Valve Corporation - version 1794537082
        -- type 'quit' to exit --
        Loading Steam API...CCompatManager::UpdateInvalidPlatformTracking: ignoring k_nAppIdAll, use YldRebuildInvalidPlatformTracking instead
        OK
        Logging in using username/password.
        Logging in user 'USERNAME' [U:1:0] to Steam Public...ERROR (Invalid Password)
        Unloading Steam API...OK


        Logging in using username/password.
        Logging in user 'USERNAME' [U:1:0] to Steam Public...
        This computer has not been authenticated for your account using Steam Guard.
        Please check your email for the message from Steam, and enter the Steam Guard
        code from that message.
        You can also enter this code at any time using 'set_steam_guard_code'
        at the console.
        Steam Guard code:ERROR (Account Logon Denied)
        Unloading Steam API...OK
    */
    public async Task LoginAsync(CancellationToken ct = default)
    {
        var credential = await ReadCachedCredentialAsync(ct);
        var command = CommandBuilder.Create(_steamBin).Quit();
        if (credential.Password != default)
            command.Login(credential.Username, credential.Password);
        else
            command.Login(credential.Username);
        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .FailFastWithCoded("InvalidCredentials", "Credentials provider are invalid", SteamCmdOutputProcessorExt.LoginFailedInvalidPassword)
        .FailFastWithCoded("RequiresSteamGuard", "Steam Guard requested.", SteamCmdOutputProcessorExt.LoginFailedSteamGuardRequired)
        .ExecAsync(ct);
    }

    public async Task LoginAsync(string username, string password, string? steamGuard, CancellationToken ct = default)
    {
        var command = CommandBuilder.Create(_steamBin).Quit();
        if (steamGuard != default)
            command.Login(username, password, steamGuard);
        else
            command.Login(username, password);
        await UpdateCredentialFileAsync(username, ct);
        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .FailFastWithCoded("InvalidCredentials", "Credentials provider are invalid", SteamCmdOutputProcessorExt.LoginFailedInvalidPassword)
        .FailFastWithCoded("RequiresSteamGuard", "Steam Guard requested.", SteamCmdOutputProcessorExt.LoginFailedSteamGuardRequired)
        .ExitCodeFailsWithCoded("AuthenticatedFailed", "Failure to authenticate.")
        .ExecAsync(ct);

    }

    public async Task LogoutAndPurgeAsync(CancellationToken ct = default)
    {
        if (_cachedSystemUsername != default && _cachedSystemConfigVdf != default)
            return;
        var cred = await ReadCachedCredentialAsync(ct);
        Pathf.DeleteFile(_persistentCredentialFile); // Clear Cred File
        var command = CommandBuilder.Create(_steamBin).Quit();
        command.Login(cred.Username);
        command.Logout();
        await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExitCodeFailsWithCoded("SteamLogoutFailed", "Couldn't logout cached user from steam.")
        .ExecAsync(ct);
    }

    public async Task<string[]> GetBranchesAsync(string appid, CancellationToken ct = default)
    {
        var command = CommandBuilder.Create(_steamBin)
            .AppInfo(appid, true)
            .Login()
            .Quit();
        var acfPath = Pathf.CombineReadyFile([Pathf.DirectorySeparatorChar, "home", SteamInfo.USERNAME, "Steam", "steamapps"], $"appmanifest_{appid}.acf");

        string branchInfo;
        try
        {
            branchInfo = await ExtractBranches(acfPath).ExecPayloadAsync<string>(ct);

        }
        catch (System.Exception)
        {
            acfPath = await CacheAppInfoAsync(appid, ct);
            branchInfo = await ExtractBranches(acfPath).ExecPayloadAsync<string>(ct);
        }


        var branches = await UpdateBranchAvailable(branchInfo, ct);
        return branches.Select(p => p.Key).ToArray();
    }

    private async Task<Dictionary<string, string>> UpdateBranchAvailable(string branches, CancellationToken ct = default)
    {
        var branchUpdate = branches.Trim().Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Split(':'))
            .Where(p => p.Length == 2)
            .ToDictionary(p => p[0], p => p[1], StringComparer.OrdinalIgnoreCase);
        string gameInfoFile = Pathf.Combine(AppContext.BaseDirectory, "config", "game_info.json");
        await _atomicFileSystem.WriteAtomicAsync(gameInfoFile, content =>
        {
            JsonNode node = JsonNode.Parse(content)!;
            var jsonArray = new JsonArray();
            foreach (var branch in branchUpdate)
                jsonArray.Add(branch.Key);
            node["SteamBranch"] = jsonArray;
            return node.ToJsonString(JsonCommonExt.Options);
        }, ct, SteamInfo.USERNAME, "u+rwX");
        return branchUpdate;
    }
    private LinuxCommandBuilderContext ExtractBranches(string file)
        => _linuxCommand
            .BuildCommand($"f={file};" + """[ -s "$f" ] && out=$(awk '/"branches"/{in_b=1; next} in_b && /"privatebranches"/{exit} in_b && /^[[:space:]]*"[^"]+"[[:space:]]*$/{gsub(/["[:space:]]/,""); b=$0} in_b && /"buildid"/{gsub(/["[:space:]]/,""); sub(/^buildid/,""); print b":"$0}' "$f" | paste -sd ';' -) && [ -n "$out" ]""")
            .AndCommand("""echo "$out" """)
            .PatchInStdOutAsPayload()
            .AutoCleanConsoleStream()
            .ExitCodeFailsWithCoded("SteamBranchesFailures", "Steam Command Failed to extract steam branches.");


    private async Task<string> CacheAppInfoAsync(string appid, CancellationToken ct = default)
    {
        var updateInfoCommand = CommandBuilder.Create(_steamBin)
            .AppInfo(appid, true)
            .Login()
            .Quit();

        var localInfo = await _linuxCommand
            .BuildCommand($"{updateInfoCommand.Compile()} ")
            .AsUser(SteamInfo.USERNAME)
            .AutoCleanConsoleStream()
            .ExitCodeFailsWithCoded("SteamAppInfoFetchFailed", "Getting Update app information failed.")
            .ExecAsync(ct);

        var outputFileTmp = Path.GetTempFileName();
        await _atomicFileSystem.WriteAtomicAsync(outputFileTmp, localInfo.StandardOutput, ct);
        return outputFileTmp;
    }
    public async Task<bool> IsUpdateAvailableAsync(string appid, CancellationToken ct)
    {
        string outputFileTmp = await CacheAppInfoAsync(appid, ct);
        var updateInfo = await _linuxCommand
            .BuildCommand($"f={outputFileTmp};" + """b=$(sed -n 's/.*"buildid"[^0-9]*\([0-9]\+\).*/\1/p' "$f"|head -1); s=$(sed -n 's/.*"StateFlags"[^0-9]*\([0-9]\+\).*/\1/p' "$f"|head -1); k=$(sed -n 's/.*"BetaKey"[^"]*"\([^"]*\)".*/\1/p' "$f"|head -1); { [ -z "$b" ] || { [ -n "$s" ] && [ "$s" != 4 ]; }; }""")
            .AndCommand("echo MISSING")
            .OrCommand("""echo "${k:-public}:$b" """)
            .PatchInStdOutAsPayload()
            .AutoCleanConsoleStream()
            .ExitCodeFailsWithCoded("SteamBranchesFailures", "Failed to extract steam app update info.")
            .ExecPayloadAsync<string>(ct);

        updateInfo = updateInfo?.Trim();
        if (string.IsNullOrEmpty(updateInfo) || updateInfo == "MISSING")
            throw new HostCodedException("GetUpdateDataFailedException", "Failed to fetch update data.");

        var localParts = updateInfo.Split(':');
        var activeBranch = localParts[0];
        var localBuildId = localParts[1];

        var branchInfo = await ExtractBranches(outputFileTmp).ExecPayloadAsync<string>(ct);
        if (string.IsNullOrWhiteSpace(branchInfo))
            return false;
        var remoteBranches = await UpdateBranchAvailable(branchInfo, ct);
        return remoteBranches.TryGetValue(activeBranch, out var remoteBuildId) && remoteBuildId != localBuildId;
    }

    public async Task<string?> IsAppInstalledAsync(string appid, CancellationToken ct = default)
    {
        var acfPath = Pathf.CombineReadyFile([Pathf.DirectorySeparatorChar, "home", SteamInfo.USERNAME, "Steam", "steamapps"], $"appmanifest_{appid}.acf");
        var buildId = await _linuxCommand
            .BuildCommand(""""awk -F'"' '/"buildid"/{b=$4} /"StateFlags"/{s=$4} /"BetaKey"/{if($4!="") k=$4} END{if(b && s=="4") print (k?k:"public")":"b}' """" + acfPath + """" 2>/dev/null"""")
            .PatchInStdOutAsPayload()
            .AsUser(SteamInfo.USERNAME)
            .AutoCleanConsoleStream()
            .ExitCodeFailsWithCoded("SteamFailedToCheckInstalledApp", "Failed to Check if app installed.")
            .ExecPayloadOrDefaultAsync<string>(default, ct);

        return string.IsNullOrWhiteSpace(buildId) ? default : buildId.Trim();
    }

    public Task UpdateAppAsync(string appid, bool validate, bool anonymous, Func<string, CancellationToken, Task> progressStatus, CancellationToken ct = default)
        => InstallAppAsync(appid, validate, anonymous, progressStatus);
}
