using GameHost.Games.Lib.Common.Extensions;
using GameHost.Games.Lib.Steam.Engine;
using GameHost.Games.Lib.Steam.Extensions;
using LunaticPanel.Core.Utils;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace GameHost.Games.Lib.Steam;

public static class RegisterServicesExt
{
    public static void AddSteamServices(this IServiceCollection services, ref List<Command> commands)
    {
        services.AddScoped<ISteamCommand, SteamCommand>();
        services.AddScoped<ISteamInstallation, SteamInstallation>();
        services.AddScoped<ISteamWorkshop, SteamWorkshop>();

    }


    public static void UseSteamServices(this IServiceProvider serviceProvider, ref List<Command> commands)
    {
        var steamLoginStatusCommand = new Command("steam_login_status", "All commands related to steam authentication status.")
            .AddOption<bool>("required", "r", "Check if steam game server requires login.")
            .AddOption<bool>("cached", "c", "Check if login is already cached and working.")
            .AddOption<bool>("vdf-lock", "vdf", "Check if login is locked by central VDF configurations.")
            .SetSteamLoginStatusActions(serviceProvider);

        var steamLoginSetupCommand = new Command("steam_login_setup", "All commands related to steam authentication setup and caching.")
            .AddOption<string>("username", "u", "Username for logging in.")
            .AddOption<string>("password", "p", "Password for logging in.")
            .AddOption<string?>("steamguard", "g", "SteamGuard for logging in.")
            .SetSteamLoginSetupActions(serviceProvider);

        commands.Add(steamLoginStatusCommand);
        commands.Add(steamLoginSetupCommand);

    }

}

