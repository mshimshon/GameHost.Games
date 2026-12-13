using GameHost.Games.Lib.Steam.Engine.Exceptions;
using GameHost.Games.Lib.Steam.Extensions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Utils.Abstraction.Logging;
using LunaticPanel.Core.Utils.LinuxCommand;
using System.Text;

namespace GameHost.Games.Lib.Steam.Engine;

internal class SteamCommand : ISteamCommand
{
    private IPluginSystemLocation _pluginSystemLocation;
    private readonly ILinuxCommand _linuxCommand;
    private IPluginUserLocation _pluginUserLocation;
    private readonly string _persistentCredentialFile;
    private readonly string _installTarget;
    private readonly string _steamBin;
    private readonly string? _cachedSystemUsername;
    private readonly string? _cachedSystemConfigVdf;

    public bool UseMasterVdf => _cachedSystemUsername != default && _cachedSystemConfigVdf != default;

    public SteamCommand(IPluginLocation pluginLocation, ILinuxCommand linuxCommand)
    {
        _pluginSystemLocation = pluginLocation;
        _linuxCommand = linuxCommand;
        _pluginUserLocation = pluginLocation;
        _persistentCredentialFile = Pathf.CombineReadyFile(_pluginSystemLocation.GetConfigBase("steam"), "login.cred");
        _installTarget = Pathf.Combine(_pluginUserLocation.GetUserBashBase("steam", SteamInfo.USERNAME));
        _steamBin = Pathf.Combine(_installTarget, "steamcmd.sh");
        _cachedSystemUsername = Environment.GetEnvironmentVariable("GMH_STEAM_SYSTEM_USER");
        _cachedSystemConfigVdf = Environment.GetEnvironmentVariable("GMH_STEAM_SYSTEM_MASTER_VDF");
    }

    internal async Task UpdateCredentialFileAsync(string username, string password, CancellationToken ct = default)
    {
        await _linuxCommand
        .BuildCommand($"[ -e {_persistentCredentialFile} ]")
        .OrCommand($"touch {_persistentCredentialFile}")
        .ExecAsync(ct);
        await _linuxCommand.BuildCommand($"chown root:root {_persistentCredentialFile}").ExecAsync(ct);
        await _linuxCommand.BuildCommand($"chmod 0600 {_persistentCredentialFile}").ExecAsync(ct);
    }
    internal async Task<CredentialModel> ReadCachedCredentialAsync(CancellationToken ct = default)
    {
        if (_cachedSystemUsername != default && _cachedSystemConfigVdf != default)
        {
            string localBase = Pathf.CombineReady(Pathf.DirectorySeparatorChar, "home", SteamInfo.USERNAME, ".local", "share", "Steam", "config");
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
        string content = await _linuxCommand
        .BuildCommand($"systemd-creds decrypt {_persistentCredentialFile} -")
        .PatchInStdOutAsPayload()
        .ExecOutputAsync<string>(ct);
        content = content.ClearNewLines();
        if (string.IsNullOrEmpty(content))
            throw new NoCachedCredentialsException();

        try
        {
            string encodeUsername = content.Split(';')[0];
            string encodedPassword = content.Split(';')[1];
            byte[] decodedUsernameBytes = Convert.FromBase64String(encodeUsername);
            string username = Encoding.UTF8.GetString(decodedUsernameBytes);
            byte[] decodedPasswordBytes = Convert.FromBase64String(encodedPassword);
            string password = Encoding.UTF8.GetString(decodedPasswordBytes);
            return new()
            {
                Password = password,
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

    public async Task DownloadWorkshopItemAsync(string appid, string workshopId, CancellationToken ct = default)
    {
        var result = await _linuxCommand
             .BuildCommand($"{_steamBin} +workshop_download_item {appid} {workshopId} +quit")
             .AsUser(SteamInfo.USERNAME)
             .AutoCleanConsoleStream()
             .ExecAsync(ct);
    }
    public Task GetLicenseAppAsync(string appid, CancellationToken ct = default) => throw new NotImplementedException();
    public async Task InstallAppAsync(string appid, bool validate, bool anonymous, CancellationToken ct = default)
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
        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExecAsync(ct);
    }

    public async Task InstallAppAsync(string appid, string beta, bool validate, bool anonymous, CancellationToken ct = default)
    {
        var command = CommandBuilder
        .Create(_steamBin)
        .AppUpdate(appid, beta, validate)
        .Quit();
        if (!anonymous)
        {
            var cred = await ReadCachedCredentialAsync(ct);
            command.Login(cred.Username);
        }

        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExecAsync(ct);
    }

    public async Task InstallAppAsync(string appid, string beta, string betaPassword, bool validate, bool anonymous, CancellationToken ct = default)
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

        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExecAsync(ct);
    }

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
        .ExecAsync(ct);
    }

    public async Task LoginAsync(string username, string password, string? steamGuard, CancellationToken ct = default)
    {
        var command = CommandBuilder.Create(_steamBin).Quit();
        if (steamGuard != default)
            command.Login(username, password, steamGuard);
        else
            command.Login(username, password);
        await UpdateCredentialFileAsync(username, password, ct);
        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExecAsync(ct);
    }
    public Task UpdateAppAsync(string appid, CancellationToken ct = default) => throw new NotImplementedException();
    public async Task LogoutAndPurgeAsync(CancellationToken ct = default)
    {
        if (_cachedSystemUsername != default && _cachedSystemConfigVdf != default)
            return;
        var cred = await ReadCachedCredentialAsync(ct);
        Pathf.DeleteFile(_persistentCredentialFile); // Clear Cred File
        var command = CommandBuilder.Create(_steamBin).Quit();
        command.Login(cred.Username);
        command.Logout();
        var result = await _linuxCommand
        .BuildCommand($"{command.Compile()} ")
        .AsUser(SteamInfo.USERNAME)
        .AutoCleanConsoleStream()
        .ExecAsync(ct);

    }

}
