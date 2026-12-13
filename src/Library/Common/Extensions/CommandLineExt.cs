using GameHost.Games.Lib.Common.Payloads.Responses;
using System.CommandLine;

namespace GameHost.Games.Lib.Common.Extensions;

public static class CommandLineExt
{
    public static async Task<bool> ExecuteCommandAsync(Func<Task> task)
    {
        bool success = await ExecuteCommandResultAsync(async () =>
        {
            await task();
            return "Success";
        });
        return success;
    }
    public static async Task<bool> ExecuteCommandResultAsync<T>(Func<Task<T>> task)
    {
        bool success = false;
        try
        {

            object? serviceResult = await task();
            var outResult = new ResultResponse()
            {
                Data = serviceResult
            };

            await outResult.PrintAsync();
            success = true;
            return success;
        }
        catch (Exception ex)
        {
            var outResult = new ResultResponse()
            {
                Error = new ErrorResponse(ex)
            };
            //Console.Error.WriteLine(ex);
            // TODO: LOG
            await outResult.PrintAsync();


            return success;
        }
    }
    public static Command AddOption<T>(this Command command, string name, string alias, string desc)
    {
        var option = new Option<T>($"--{name}", $"-{alias}")
        {
            Description = desc
        };
        command.Options.Add(option);
        return command;
    }

    public static async Task PrintHelp(this Command command)
    {

        foreach (var option in command.Options)
        {
            Console.Error.WriteLine($"{string.Join(',', [option.Name, .. option.Aliases])} - {option.Description}");
        }
        foreach (Command subCommand in command.Subcommands)
        {
            Console.Error.WriteLine($"{string.Join(',', [subCommand.Name, .. subCommand.Aliases])} - {subCommand.Description}");
        }
        var outResult = new ResultResponse()
        {
            Error = new ErrorResponse(nameof(PrintHelp), "Command not available")

        };
        await outResult.PrintAsync();

    }
    public static RootCommand WithSubCommand(this RootCommand rootCommand, Command command)
    {
        rootCommand.Subcommands.Add(command);
        return rootCommand;
    }
}
