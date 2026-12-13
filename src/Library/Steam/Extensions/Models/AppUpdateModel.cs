using System;

namespace GameHost.Games.Lib.Steam.Extensions;

internal sealed record AppUpdateModel(string AppId, string Beta, bool Validate)
{
    public string? BetaPassword { get; init; }
}
