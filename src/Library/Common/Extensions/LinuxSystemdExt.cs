using GameHost.Games.Lib.Common.Payloads.Responses;
using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using System;

namespace GameHost.Games.Lib.Common.Extensions;

public static class LinuxSystemdExt
{
    public static async Task<ServerStatus> GetServiceStatus(this ILinuxCommand linuxCommand, string serviceName, CancellationToken ct = default)
    {
        string status = await linuxCommand
            .BuildCommand($"systemctl show -p ActiveState --value {serviceName}.service")
            .ExecOutputAsync<string>(ct);
        status = status.Trim().ClearNewLines().ClearSpaces();
        if (status.Equals("active", StringComparison.OrdinalIgnoreCase) || status.Equals("reloading", StringComparison.OrdinalIgnoreCase))
            return ServerStatus.Started;
        else if (status.Equals("inactive", StringComparison.OrdinalIgnoreCase))
            return ServerStatus.Stopped;
        else if (status.Equals("failed", StringComparison.OrdinalIgnoreCase))
            return ServerStatus.Stopped;
        else if (status.Equals("activating", StringComparison.OrdinalIgnoreCase))
            return ServerStatus.Activating;
        else if (status.Equals("deactivating", StringComparison.OrdinalIgnoreCase))
            return ServerStatus.Deactivating;
        return ServerStatus.Unknown;
    }
}
