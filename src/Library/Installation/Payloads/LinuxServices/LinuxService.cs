using System;

namespace GameHost.Games.Lib.Installation.Payloads.LinuxServices;

public sealed record LinuxService
{
    public string ExecStart { get; init; } = default!;
    public string WorkingDirectory { get; init; } = default!;
}
