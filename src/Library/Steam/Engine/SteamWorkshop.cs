using GameHost.Games.Lib.Steam.Engine.Exceptions;
using GameHost.Games.Lib.Steam.Payloads;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Utils.Abstraction.Logging;
using LunaticPanel.Core.Utils.LinuxCommand;
using System.Text;

namespace GameHost.Games.Lib.Steam.Engine;

internal class SteamWorkshop : ISteamWorkshop
{
    private IPluginSystemLocation _pluginSystemLocation;
    private readonly ILinuxCommand _linuxCommand;
    private IPluginUserLocation _pluginUserLocation;
    private readonly string _persistentCredentialFile;
    public SteamWorkshop(IPluginLocation pluginLocation, ILinuxCommand linuxCommand)
    {
        _pluginSystemLocation = pluginLocation;
        _linuxCommand = linuxCommand;
        _pluginUserLocation = pluginLocation;
        _persistentCredentialFile = Pathf.CombineReadyFile(_pluginSystemLocation.GetConfigBase("steam"), "login.cred");
    }

    public Task SearchWorkshopAsync(string query, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<List<WorkshopItemPayload>> GetWorkshopItemsAsync(string id, CancellationToken ct = default) => throw new NotImplementedException();
    public Task<List<WorkshopItemPayload>> GetWorkshopItemsAsync(string id, string apikey, CancellationToken ct = default) => throw new NotImplementedException();
}
