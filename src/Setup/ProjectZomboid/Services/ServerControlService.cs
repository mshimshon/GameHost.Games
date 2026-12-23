using GameHost.Games.Lib.Installation;
using GameHost.Games.Lib.Installation.Optionals;
using GameHost.Games.Lib.Installation.Payloads.Responses.Status;
using GameHost.Games.ProjectZomboid.Console.Extensions;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Utils.Abstraction.IO;
using GameHost.Games.Lib.Common.Extensions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;

namespace GameHost.Games.ProjectZomboid.Console.Services;

internal class ServerControlService : IServerControl
{
    private readonly IStartParamsHelper _startParamsHelper;
    private readonly IServerModControl _serverModControl;
    private readonly ILinuxCommand _linuxCommand;
    private readonly IAtomicFileSystem _safeFileWriter;
    private readonly IPluginLocation _pluginLocation;
    private readonly string _serviceEnvironmentFile;
    public ServerControlService(
        IStartParamsHelper startParamsHelper,
        IServerModControl serverModControl,
        ILinuxCommand linuxCommand,
        IAtomicFileSystem safeFileWriter, IPluginLocation pluginLocation)
    {
        _startParamsHelper = startParamsHelper;
        _serverModControl = serverModControl;
        _linuxCommand = linuxCommand;
        _safeFileWriter = safeFileWriter;
        _pluginLocation = pluginLocation;
        _serviceEnvironmentFile = _pluginLocation.GetConfigFor(InstallationInfo.PLUGIN_MODULE_NAME, $"{BaseInfo.SERVICE_ID}.env");
    }

    public Task ConsoleAsync(Func<string, Task> consoleStream, CancellationToken ct = default) => Task.CompletedTask;

    public async Task RestartAsync(CancellationToken ct = default)
    {
        // await EnsureConfigCreated(ct);
        await ApplyStartupParameters(ct);
        await _serverModControl.ProcessModListAsync(ct);
        await _linuxCommand.BuildCommand($"systemctl restart {BaseInfo.SERVICE_ID}")
            .ExitCodeFailsWithCoded("RestartGameServerFailedException", "Restart failed, check logs.")
            .ExecAsync(ct);
    }
    public async Task StartAsync(CancellationToken ct = default)
    {
        // await EnsureConfigCreated(ct);
        await ApplyStartupParameters(ct);
        await _serverModControl.ProcessModListAsync(ct);
        await _linuxCommand.BuildCommand($"systemctl start {BaseInfo.SERVICE_ID}")
            .ExitCodeFailsWithCoded("StartGameServerFailedException", "Start failed, check logs.")
            .ExecAsync(ct);
    }

    public async Task<ServerStatusResponse> StatusAsync(CancellationToken ct = default)
    {
        var status = await _linuxCommand.GetServiceStatus(BaseInfo.SERVICE_ID, ct);
        // dig -4 +short txt ch whoami.cloudflare @1.1.1.1 | tr -d '"'
        string ip = await _linuxCommand.GetPublicIp(ct);
        var details = new ServerStatusResponse()
        {
            Status = status,
            ConnectionInfo = new ConnectionInfoResponse()
            {
                Address = ip.ClearNewLines().ClearSpaces(),
            }
        };

        // TODO: Get from Configuration File Too
        var serverPort = new PortInfoResponse()
        {
            Name = "Server",
            Port = await _startParamsHelper.GetStartupValueFor("-port", ct) ?? "-1",
            Protocol = "UDP"
        };

        var serverPortUDP = new PortInfoResponse()
        {
            Name = "Server",
            Port = await _startParamsHelper.GetStartupValueFor("-udpport", ct) ?? "-1",
            Protocol = "UDP"
        };
        details.ConnectionInfo.PortInfoResponses.Add(serverPort);
        details.ConnectionInfo.PortInfoResponses.Add(serverPortUDP);
        return details;
    }

    public Task StopAsync(CancellationToken ct = default)
        => _linuxCommand.BuildCommand($"systemctl stop {BaseInfo.SERVICE_ID}")
            .ExitCodeFailsWithCoded("StopGameServerFailedException", "Stop failed, check logs.")
            .ExecAsync(ct);

    private async Task ApplyStartupParameters(CancellationToken ct = default)
    {
        // TODO: We need more information such as wrapper and seperator for special cases like PZ -Xmx="2048M" -> -Xmx2048M some args requires = others not
        var startup = await _startParamsHelper.GetStartupParametersAsync(ct);

        if (string.IsNullOrWhiteSpace(startup))
        {

            await _linuxCommand.WriteIntoConfigFile(new()
            {
                {BaseInfo.SERVICE_STARTUP_ARG_VAR, $"\"-servername {BaseInfo.SERVICE_ID}\"" },
            }, _serviceEnvironmentFile, _safeFileWriter, ct);
            return;
        }
        await _linuxCommand.WriteIntoConfigFile(new()
            {
                { BaseInfo.SERVICE_STARTUP_ARG_VAR, $"\"{startup}\"" }
            }, _serviceEnvironmentFile, _safeFileWriter, ct);
    }

    // private async Task EnsureConfigCreated(CancellationToken ct = default)
    // {
    //     var configFileTarget = await _startParamsHelper.GetStartupValueFor(BaseInfo.SERVERNAME_KEY, ct);
    //     if (configFileTarget == default) return;
    //     string configFilePath = string.Format(BaseInfo.CONFIG_FILE_PATH, configFileTarget);
    //     bool configDoesExist = File.Exists(configFilePath);
    //     if (configDoesExist) return;
    //     File.Copy(BaseInfo.DEFAULT_CONFIG, configFilePath);
    // }
}
