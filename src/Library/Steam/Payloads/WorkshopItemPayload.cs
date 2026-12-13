using System;

namespace GameHost.Games.Lib.Steam.Payloads;

public sealed record WorkshopItemPayload
{
    public string Title { get; set; } = default!;
    public string Id { get; set; } = default!;
    public string Cover { get; set; } = default!;
    public string Description { get; set; } = default!;
    public List<string> Dependencies { get; set; } = new();
}
