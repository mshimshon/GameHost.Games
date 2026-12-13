namespace GameHost.Games.Lib.Steam;

public interface ISteamGameInfo
{
    bool LoginRequired { get; }
    string AppId { get; }

}
