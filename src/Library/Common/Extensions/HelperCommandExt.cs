using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;

namespace GameHost.Games.Lib.Common.Extensions;

public static class HelperCommandExt
{
    public static LinuxCommandBuilderContext CheckUsernameExistCommand(this ILinuxCommand linuxCommand, string username)
    {
        LinuxCommandBuilderContext? result = linuxCommand
            .BuildCommand($"id -u {username} >/dev/null")
            .AndPrintPayload(bool.TrueString)
            .OrPrintPayload(bool.FalseString);
        return result;
    }


    public static LinuxCommandBuilderContext CheckDependencyCommand(this ILinuxCommand linuxCommand, string[] deps)
    {
        return linuxCommand
            .BuildCommand($"dpkg -s {string.Join(' ', deps)} >/dev/null")
            .AndPrintPayload(bool.TrueString)
            .OrPrintPayload(bool.FalseString);
    }


}
