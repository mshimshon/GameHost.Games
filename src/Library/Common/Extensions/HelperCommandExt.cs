using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand.Helper;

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

    public static LinuxCommandBuilderContext FixPermissions(this ILinuxCommand linuxCommand, string chown, string chmod, string folder, bool recursive = false)
    {
        return linuxCommand
        .BuildCommand($"chown{(recursive ? " -R" : "")} {chown} {folder}")
        .AndCommand($"chmod{(recursive ? " -R" : "")} {chmod} {folder}")
        .ExitCodeFailsWithCoded("PermissionFixFailed", $"Failed to fix permissions {chown} or {chmod} on folder {folder}.");
    }


    public static async Task<string> GetPublicIp(this ILinuxCommand linuxCommand, CancellationToken ct = default)
    {
        string? ip = Environment.GetEnvironmentVariable(CommonInfo.IP_PREDEFINED_VARIABLE);
        if (ip == default)
            ip = await linuxCommand
                    .BuildCommand("""dig -4 +short txt ch whoami.cloudflare @1.1.1.1 | tr -d '"'""")
                    .ExecOutputOrDefaultAsync("??.??.???.???", ct);

        return ip.ClearNewLines().ClearSpaces().CleanFromColorCodes();
    }

}
