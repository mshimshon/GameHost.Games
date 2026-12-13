using GameHost.Games.Lib.Installation;
using GameHost.Games.Lib.Installation.Optionals;
using GameHost.Games.Lib.LinuxGameServerManager;
using GameHost.Games.Lib.Steam;
using GameHost.Games.ProjectZomboid.Console.Services;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

var builder = new ConsoleApplicationBuilder(args);
List<Command> extra = new();
builder.Services.AddInstallationServices();
builder.Services.AddLinuxGameServerManagerServices();
builder.Services.AddSteamServices(ref extra);

builder.Services.AddScoped<IServerInstallation, ServerInstallationService>();
builder.Services.AddScoped<IServerControl, ServerControlService>();
builder.Services.AddScoped<IServerModControl, ServerModControlService>();

var app = builder.Build();

await app.RunAsync(default, extra.ToArray());
