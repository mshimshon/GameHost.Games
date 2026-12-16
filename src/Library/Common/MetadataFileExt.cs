using GameHost.Games.Library.Common.Payloads.Responses.GameInfo;
using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Utils.Abstraction.IO;
using System;
using System.Text.Json;

namespace GameHost.Games.Lib.Common;

public static class MetadataFileExt
{

    public static GameInfoResponse LoadGameInformation()
    {
        // string gameInfoFile = _pluginUserLocation.
        //     GetUserBashFor(LinuxGameServerKeys.MODULE_NAME, [BaseInfo.SERVER_CONTROL, BaseInfo.SERVER_CONTROL_CONFIG], BaseInfo.GAME_INFO_FILENAME);
        string gameInfoFile = Pathf.Combine(Environment.CurrentDirectory, "config", "game_info.json");
        if (!File.Exists(gameInfoFile))
            throw new HostCodedException("GameInfoJsonNotFound", "game_info.json not found in config directory.");
        try
        {
            string json = File.ReadAllText(gameInfoFile);
            var value = JsonSerializer.Deserialize<GameInfoResponse>(json, JsonCommonExt.Options);
            if (value == default)
                throw new HostCodedException("GameInfoJsonCorrupted", "game_info.json not able to deserialize probably corrupted.");
            return value;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            throw new HostCodedException("GameInfoJsonCorrupted", "game_info.json not able to deserialize probably corrupted.");
        }
    }


    public static async Task UpdateGameInformation(GameInfoResponse gameInfoResponse, IAtomicFileSystem atomicFileSystem)
    {
        try
        {
            string gameInfoFile = Pathf.CombineReadyFile([Environment.CurrentDirectory, "config"], "game_info.json");
            var value = JsonSerializer.Serialize(gameInfoResponse, JsonCommonExt.Options);
            await atomicFileSystem.WriteAtomicAsync(gameInfoFile, value);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            throw new HostCodedException("GameInfoUpdateFailed", "game_info.json not able to update gameinfo.");
        }
    }
}
