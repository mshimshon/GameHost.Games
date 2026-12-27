using GameHost.Keys.Features;
using GameHost.Games.Lib.Installation.Payloads.Responses;
using GameHost.Games.Lib.Installation.Exceptions;
using LunaticPanel.Core.Abstraction.Plugin;
using System.Text.Json;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Utils.Abstraction.Logging;
using GameHost.Games.Library.Common.Payloads.Responses.GameInfo;

namespace GameHost.Games.Lib.Installation.Services;

internal class MetadataService : IMetadataService
{
    private readonly ManifestResponse _manifest;
    private readonly GameInfoResponse _gameInfo;
    private readonly IPluginUserLocation _pluginUserLocation;

    public MetadataService(IPluginLocation pluginLocation)
    {
        _pluginUserLocation = pluginLocation;
        _pluginUserLocation.SetUsername(InstallationInfo.USERNAME);
        _manifest = LoadManifest();
        _gameInfo = LoadGameInformation();
    }
    private ManifestResponse LoadManifest()
    {
        // string manifestFile = _pluginUserLocation. MANIFEST_FILENAME
        //     GetUserBashFor(LinuxGameServerKeys.MODULE_NAME, [BaseInfo.SERVER_CONTROL, BaseInfo.SERVER_CONTROL_CONFIG], BaseInfo.MANIFEST_FILENAME);
        string manifestFile = Pathf.Combine(AppContext.BaseDirectory, "config", InstallationInfo.MANIFEST_FILENAME);
        CrazyReportConsole.ReportHighlight($"{manifestFile}");
        if (!File.Exists(manifestFile)) throw new ManifestNotFoundException();
        try
        {
            string json = File.ReadAllText(manifestFile);
            var value = JsonSerializer.Deserialize<ManifestResponse>(json, JsonCommonExt.Options);
            if (value == default)
                throw new FailedToReadManifestException();
            return value;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            throw new FailedToReadManifestException();
        }
    }

    private GameInfoResponse LoadGameInformation()
    {
        // string gameInfoFile = _pluginUserLocation.
        //     GetUserBashFor(LinuxGameServerKeys.MODULE_NAME, [BaseInfo.SERVER_CONTROL, BaseInfo.SERVER_CONTROL_CONFIG], BaseInfo.GAME_INFO_FILENAME);
        string gameInfoFile = Pathf.Combine(AppContext.BaseDirectory, "config", "game_info.json");
        if (!File.Exists(gameInfoFile)) throw new GameInfoNotFoundException();
        try
        {
            string json = File.ReadAllText(gameInfoFile);
            var value = JsonSerializer.Deserialize<GameInfoResponse>(json, JsonCommonExt.Options);
            if (value == default)
                throw new FailedToReadGameInfoException();
            return value;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            throw new FailedToReadGameInfoException();
        }
    }

    public Task<GameInfoResponse> GetGameInfoAsync(CancellationToken ct = default)
    => Task.FromResult(_gameInfo);

    public Task<ManifestResponse> GetManifestAsync(CancellationToken ct = default)
        => Task.FromResult(_manifest);
}
