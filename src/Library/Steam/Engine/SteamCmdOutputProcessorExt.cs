using System;

namespace GameHost.Games.Lib.Steam.Engine;

public static class SteamCmdOutputProcessorExt
{
    public const string LOGIN_INVALID_PASSWORD_INDICATOR = "ERROR (Invalid Password)";
    public const string LOGIN_STEAMGUARD_INDICATOR = "using 'set_steam_guard_code'";
    public static bool LoginFailedInvalidPassword(string line)
        => line.Contains(LOGIN_INVALID_PASSWORD_INDICATOR, StringComparison.OrdinalIgnoreCase);
    public static bool LoginFailedSteamGuardRequired(string line)
        => line.Contains(LOGIN_STEAMGUARD_INDICATOR, StringComparison.OrdinalIgnoreCase);


    // public static Task InstallProgressProcessor(string line, Func<string, CancellationToken, Task> onProgress)
    // {

    // }

}
