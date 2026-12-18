using LunaticPanel.Core.Utils.Abstraction.Logging;
using System;
using System.Text.RegularExpressions;

namespace GameHost.Games.Lib.Steam.Engine;

public static class SteamCmdOutputProcessorExt
{
    public const string LOGIN_INVALID_PASSWORD_INDICATOR = "ERROR (Invalid Password)";
    public const string LOGIN_STEAMGUARD_INDICATOR = "using 'set_steam_guard_code'";
    public const string APP_INSTALLED_INDICATOR = "Success! App '{0}' fully installed.";
    public const string PROGRESS_REGEX = @"(0x([0-9a-fA-F]+)).*?progress:\s*(\d+\.\d+)";
    public static bool LoginFailedInvalidPassword(string line)
        => line.Contains(LOGIN_INVALID_PASSWORD_INDICATOR, StringComparison.OrdinalIgnoreCase);
    public static bool LoginFailedSteamGuardRequired(string line)
        => line.Contains(LOGIN_STEAMGUARD_INDICATOR, StringComparison.OrdinalIgnoreCase);

    /*
        Preparing to unpack .../027-at-spi2-common_2.56.2-1+deb13u2_all.deb ...
        Setting up media-types (13.0.0) ...
        Please reboot the system when convenient.
        Update state (0x61) downloading, progress: 96.97 (7021629891 / 7240773647)
        Update state (0x81) verifying update, progress: 97.94 (7091875955 / 7240773647
        Update state (0x101) committing, progress: 19.37 (1402428395 / 7240773647)
    */
    public static async Task InstallProgressProcessor(string line, CancellationToken ct, Func<string, CancellationToken, Task> onProgress)
    {
        MatchCollection matches = Regex.Matches(line, PROGRESS_REGEX);
        if (matches.Count <= 0) return;
        string hex = matches[0].Groups[1].Value;
        string progress = matches[0].Groups[3].Value;
        CrazyReportConsole.ReportHighlight($"{hex} = {progress}");
        if (hex.Equals("0x61", StringComparison.OrdinalIgnoreCase))
            await onProgress.Invoke($"Downloading {progress}...", ct);
        else if (hex.Equals("0x81", StringComparison.OrdinalIgnoreCase) || hex.Equals("0x5", StringComparison.OrdinalIgnoreCase))
            await onProgress.Invoke($"Validating {progress}...", ct);
        else if (hex.Equals("0x101", StringComparison.OrdinalIgnoreCase))
            await onProgress.Invoke($"Installing {progress}...", ct);
    }

}
