using GameHost.Games.Lib.Steam.Payloads;
using System.Reflection.Metadata;

namespace GameHost.Games.Lib.Steam;

public interface ISteamWorkshop
{
    const string API_ENDPOINT = "https://api.steampowered.com/IPublishedFileService/GetDetails/v1/";
    const string PUB_ENPOINT = "https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/";
    Task SearchWorkshopAsync(string query, CancellationToken ct = default);
    Task<List<WorkshopItemPayload>> GetWorkshopItemsAsync(string id, CancellationToken ct = default);
    Task<List<WorkshopItemPayload>> GetWorkshopItemsAsync(string id, string apikey, CancellationToken ct = default);
}
