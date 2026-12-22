using GameHost.Games.Lib.Common.Payloads.Responses;

namespace GameHost.Games.Lib.Installation.Payloads.Responses.Status;

public sealed record ServerStatusResponse
{
    public ServerStatus Status { get; set; } = ServerStatus.Unknown;
    public ConnectionInfoResponse? ConnectionInfo { get; set; }
}
