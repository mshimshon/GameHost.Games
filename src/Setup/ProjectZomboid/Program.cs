using GameHost.Games.Lib.Installation;
using GameHost.Games.Lib.Installation.Optionals;
using GameHost.Games.Lib.LinuxGameServerManager;
using GameHost.Games.Lib.Steam;
using GameHost.Games.ProjectZomboid.Console.Services;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;
using System.Diagnostics;
do
{
    System.Console.WriteLine("Awaiting Debugger");
    await Task.Delay(1000);
} while (!Debugger.IsAttached);
var builder = new ConsoleApplicationBuilder(args);
List<Command> extra = new();
builder.Services.AddInstallationServices();
builder.Services.AddLinuxGameServerManagerServices();
builder.Services.AddSteamServices(ref extra);

builder.Services.AddScoped<IServerInstallation, ServerInstallationService>();
builder.Services.AddScoped<IServerControl, ServerControlService>();
builder.Services.AddScoped<ISteamGameInfo, SteamGameInfoService>();
builder.Services.AddScoped<IServerModControl, ServerModControlService>();

var app = builder.Build();
app.ServiceProvider.UseSteamServices(ref extra);
await app.RunAsync(default, args, extra.ToArray());
