using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using System;

namespace GameHost.Games.Lib.Common.Extensions;

public static class LinuxCommandExt
{
    public static void EnsureSuccess(this ILinuxCommandResult result, string code, string message)
    {
        if (result.Failed)
            throw new HostCodedException(code, message);
    }


}
