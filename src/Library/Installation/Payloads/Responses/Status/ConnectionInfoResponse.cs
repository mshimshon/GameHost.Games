namespace GameHost.Games.Lib.Installation.Payloads.Responses.Status;

public record ConnectionInfoResponse
{

    public string Address { get; set; } = default!;
    public List<PortInfoResponse> PortInfo { get; set; } = new();
}
