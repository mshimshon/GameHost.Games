using LunaticPanel.Core.Abstraction.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.CommandLine;
using static GameHost.Games.Lib.Common.Extensions.CommandLineExt;
namespace GameHost.Games.Lib.Steam.Extensions;

internal static class SteamLoginStatusHandlerExt
{
    public static Command SetSteamLoginStatusActions(this Command command, IServiceProvider serviceProvider)
    {

        command.SetAction(async (parseResult, ct) =>
        {
            var gameInfo = serviceProvider.GetRequiredService<ISteamGameInfo>();
            var steamCommand = serviceProvider.GetRequiredService<ISteamCommand>();
            bool success = false;
            if (parseResult.GetValue<bool>("--required"))
                success = await ExecuteCommandResultAsync(() => Task.FromResult(gameInfo.LoginRequired));
            else if (parseResult.GetValue<bool>("--vdf-lock"))
                success = await ExecuteCommandResultAsync(() => Task.FromResult(steamCommand.UseMasterVdf));
            else if (parseResult.GetValue<bool>("--cached"))
                success = await ExecuteCommandAsync(() => steamCommand.LoginAsync(ct));
            else
                await command.PrintHelp();
            if (success)
                Environment.Exit(0);
            else
                Environment.Exit(1);
        });
        return command;
    }

    public static Command SetSteamLoginSetupActions(this Command command, IServiceProvider serviceProvider)
    {
        var steamCommand = serviceProvider.GetRequiredService<ISteamCommand>();
        command.SetAction(async (parseResult, ct) =>
        {
            bool success = false;
            string? username = parseResult.GetValue<string>("--username");
            string? password = parseResult.GetValue<string>("--password");
            string? steamguard = parseResult.GetValue<string?>("--steamguard");
            if (username != default && password != default)
                success = await ExecuteCommandAsync(async () => await steamCommand.LoginAsync(username, password, steamguard, ct));
            else
                await command.PrintHelp();

            if (success)
                Environment.Exit(0);
            else
                Environment.Exit(1);
        });
        return command;
    }
}
