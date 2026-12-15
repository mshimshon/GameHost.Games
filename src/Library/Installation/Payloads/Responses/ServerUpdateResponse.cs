namespace GameHost.Games.Lib.Installation.Payloads.Responses;

public sealed record ServerUpdateResponse
{
    public bool IsUpdateAvailable { get; init; }
}
