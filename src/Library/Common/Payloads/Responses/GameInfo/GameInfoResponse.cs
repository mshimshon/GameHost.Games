using GameHost.Games.Library.Common.Payloads.Responses.Mods;
using System.Text.Json.Serialization;

namespace GameHost.Games.Library.Common.Payloads.Responses.GameInfo;

public sealed class GameInfoResponse
{
    public string Name { get; set; } = default!;
    public bool Steam { get; set; }
    public string? SteamAppId { get; set; }
    public bool Modding { get; set; }
    public bool Workshop { get; set; }
    public bool ManualModUpload { get; set; }
    public List<GameStartupParameterResponse> StartupParameters { get; init; } = new();

    public Dictionary<string, ModSchematicResponse>? Schema { get; set; }
}
