namespace GameHost.Games.Library.Common.Payloads.Responses.Mods;

public sealed record ModFeatureResponse
{
    public bool Modding { get; set; }
    public bool ManualModDownload { get; set; }
}
