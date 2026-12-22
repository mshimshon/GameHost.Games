using GameHost.Games.Lib.Installation;
using GameHost.Games.Lib.Installation.Optionals;
using GameHost.Games.Lib.Installation.Payloads.Responses.Status;
using GameHost.Games.Lib.LinuxGameServerManager;
using GameHost.Games.ProjectZomboid.Console.Extensions;
using LinuxGameServerManager.Extension;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Utils.Abstraction.IO;
using GameHost.Games.Lib.Common.Extensions;

namespace GameHost.Games.ProjectZomboid.Console.Services;

internal class ServerControlService : IServerControl
{
    private readonly IStartParamsHelper _startParamsHelper;
    private readonly IServerModControl _serverModControl;
    private readonly ILinuxCommand _linuxCommand;
    private readonly IAtomicFileSystem _safeFileWriter;

    public ServerControlService(
        IStartParamsHelper startParamsHelper,
        IServerModControl serverModControl,
        ILinuxCommand linuxCommand,
        IAtomicFileSystem safeFileWriter)
    {
        _startParamsHelper = startParamsHelper;
        _serverModControl = serverModControl;
        _linuxCommand = linuxCommand;
        _safeFileWriter = safeFileWriter;
    }

    public Task ConsoleAsync(Func<string, Task> consoleStream, CancellationToken ct = default) => Task.CompletedTask;

    public async Task RestartAsync(CancellationToken ct = default)
    {
        await EnsureConfigCreated(ct);
        await ApplyStartupParameters(ct);
        await _serverModControl.ProcessModListAsync(ct);
        await _linuxCommand.BuildCommand($"systemctl restart projectzomboid")
            .ExitCodeFailsWithCoded("RestartGameServerFailedException", "Restart failed, check logs.")
            .ExecAsync(ct);
    }
    public async Task StartAsync(CancellationToken ct = default)
    {
        await EnsureConfigCreated(ct);
        await ApplyStartupParameters(ct);
        await _serverModControl.ProcessModListAsync(ct);
        await _linuxCommand.BuildCommand($"systemctl start projectzomboid")
            .ExitCodeFailsWithCoded("StartGameServerFailedException", "Start failed, check logs.")
            .ExecAsync(ct);
    }

    public async Task<ServerStatusResponse> StatusAsync(CancellationToken ct = default)
    {
        var status = await _linuxCommand.GetServiceStatus("projectzomboid", ct);
        // dig -4 +short txt ch whoami.cloudflare @1.1.1.1 | tr -d '"'
        string? ip = Environment.GetEnvironmentVariable(InstallationConfiguration.IP_PREDEFINED_VARIABLE);
        if (ip == default)
            ip = await _linuxCommand.BuildCommand("""dig -4 +short txt ch whoami.cloudflare @1.1.1.1 | tr -d '"'""")
                    .ExecOutputOrDefaultAsync("??.??.???.???", ct);

        var details = new ServerStatusResponse()
        {
            Status = status,
            ConnectionInfo = new ConnectionInfoResponse()
            {
                Address = ip,
            }
        };

        // TODO: Get from Configuration File Too
        var serverPort = new PortInfoResponse()
        {
            Name = "Server",
            Port = await _startParamsHelper.GetStartupValueFor("-port", ct) ?? "-1",
            Protocol = "TCP"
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
        => _linuxCommand.BuildCommand($"systemctl stop projectzomboid")
            .ExitCodeFailsWithCoded("StopGameServerFailedException", "Stop failed, check logs.")
            .ExecAsync(ct);

    private async Task ApplyStartupParameters(CancellationToken ct = default)
    {
        var startup = await _startParamsHelper.GetStartupParametersAsync(ct);
        if (string.IsNullOrWhiteSpace(startup))
        {
            await _linuxCommand.WriteIntoConfigFile(new()
            {
                {BaseInfo.PZ_CONFIG_LGSM_STARTPARAMS_KEY, "\"-servername ${selfname}\"" },
            }, BaseInfo.PZ_CONFIG_LGSM_GLOBAL, _safeFileWriter, ct);
            return;
        }
        await _linuxCommand.WriteIntoConfigFile(new()
            {
                { BaseInfo.PZ_CONFIG_LGSM_STARTPARAMS_KEY, $"\"{startup}\"" }
            }, BaseInfo.PZ_CONFIG_LGSM_GLOBAL, _safeFileWriter, ct);
    }

    private async Task EnsureConfigCreated(CancellationToken ct = default)
    {
        var configFileTarget = await _startParamsHelper.GetStartupValueFor(BaseInfo.SERVERNAME_KEY, ct);
        if (configFileTarget == default) return;
        string configFilePath = string.Format(BaseInfo.CONFIG_FILE_PATH, configFileTarget);
        bool configDoesExist = File.Exists(configFilePath);
        if (configDoesExist) return;
        File.Copy(BaseInfo.DEFAULT_CONFIG, configFilePath);
    }
}
