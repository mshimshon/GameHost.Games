using GameHost.Games.Lib.Steam;
using System;

namespace GameHost.Games.ProjectZomboid.Console.Services;

public class SteamGameInfoService : ISteamGameInfo
{
    public bool LoginRequired => false;

    public string AppId => BaseInfo.STEAM_APPID;
}
