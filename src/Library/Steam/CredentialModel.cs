using System;

namespace GameHost.Games.Lib.Steam;

internal sealed record CredentialModel
{
    public string Username { get; init; } = default!;
    public string? Password { get; init; }
}
