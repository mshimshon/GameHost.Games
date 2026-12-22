namespace GameHost.Games.Lib.Installation.Payloads.Responses.Status;


public sealed record PortInfoResponse
{
    public string Name { get; set; } = default!;
    public string Port { get; set; } = default!;
    public string Protocol { get; set; } = default!;
}
