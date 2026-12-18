using System;

namespace GameHost.Games.Lib.Steam.Extensions;

internal class CommandBuilder
{
    private readonly string _binary;
    private string? _username;
    private Dictionary<string, string> _workshopItems = new();
    private List<AppUninstallModel> _uninstall = new();
    private List<AppUpdateModel> _appUpdate = new();
    private List<AppInfoModel> _appInfo = new();
    private string? _password;
    private string? _steamguard;
    private bool _quit;
    private bool _logout;


    public static CommandBuilder Create(string bin) => new CommandBuilder(bin);
    public CommandBuilder(string binary)
    {
        _binary = binary;
    }
    public CommandBuilder Logout()
    {
        _logout = true;
        return this;
    }
    public CommandBuilder Quit()
    {
        _quit = true;
        return this;
    }

    public CommandBuilder Login()
    {
        _username = "anonymous";
        return this;
    }

    public CommandBuilder Login(string username)
    {
        _username = username;
        return this;
    }

    public CommandBuilder Login(string username, string password)
    {
        _username = username;
        _password = password;
        return this;
    }

    public CommandBuilder Login(string username, string password, string steamguard)
    {
        _username = username;
        _password = password;
        _steamguard = steamguard;
        return this;
    }
    public CommandBuilder Workshop(string appId, string workshopId)
    {
        if (_workshopItems.ContainsKey(workshopId)) return this;
        _workshopItems[workshopId] = appId;
        return this;
    }

    public CommandBuilder AppUpdate(string appId, bool validate)
    {
        _appUpdate.Add(new AppUpdateModel(appId, "public", validate));
        return this;
    }
    public CommandBuilder AppUninstall(string appId)
    {
        _uninstall.Add(new AppUninstallModel(appId));
        return this;
    }

    public CommandBuilder AppInfo(string appId, bool force)
    {
        _appInfo.Add(new AppInfoModel(appId, force));
        return this;
    }

    public CommandBuilder AppUpdate(string appId, string beta, bool validate)
    {
        _appUpdate.Add(new AppUpdateModel(appId, beta, validate));
        return this;
    }

    public CommandBuilder AppUpdate(string appId, string beta, string betaPassword, bool validate)
    {
        _appUpdate.Add(new AppUpdateModel(appId, beta, validate) { BetaPassword = betaPassword });
        return this;
    }

    public string Compile()
    {
        List<string> lines = [_binary];
        if (_username != default && _password != default && _steamguard != default)
            lines.Add($"+login {_username} {_password} {_steamguard}");
        else if (_username != default && _password != default)
            lines.Add($"+login {_username} {_password}");
        else if (_username != default)
            lines.Add($"+login {_username}");

        foreach (var item in _appUpdate)
            lines.Add($"+app_update {item.AppId} -beta {item.Beta}{(item.BetaPassword != default ? $" -betapassword {item.BetaPassword}" : "")}{(item.Validate ? " validate" : "")}");

        foreach (var item in _appInfo)
            lines.Add($"{(item.Force ? "+app_info_update 1 " : "")}+app_info_print {item.AppId}");

        foreach (var item in _uninstall)
            lines.Add($"+app_uninstall {item.AppId}");

        foreach (var item in _workshopItems)
            lines.Add($"+workshop_download_item {item.Value} {item.Key}");

        if (_logout)
            lines.Add("+logout");
        if (_quit)
            lines.Add("+quit");

        return string.Join(' ', lines);

    }
}
