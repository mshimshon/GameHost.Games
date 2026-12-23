using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using System;
using System.Text;
using System.Xml.Linq;

namespace GameHost.Games.Lib.Installation.Services;

public sealed class LinuxSystemdBuilderService : ILinuxSystemdBuilderService
{
    /*
            string bin = GetGameBin();
            string envrionment = _pluginSystemLocation.GetConfigFor("systemd", ".env");
            string appdata = _pluginSystemLocation.GetAppDataBase("systemd", "logs");
            string latestLogFile = Pathf.CombineReadyFile(appdata, "latest.log");
            string gameWorkingDir = Path.GetDirectoryName(bin)!;
            StringBuilder service = new StringBuilder();
            service.AppendLine("[Unit]");
            service.AppendLine("Description=GameHost Server Service");
            service.AppendLine("After=network-online.target");
            service.AppendLine("Wants=network-online.target");

            service.AppendLine("[Service]");
            service.AppendLine("Type=simple");
            service.AppendLine($"User={BaseInfo.USERNAME}");
            service.AppendLine($"Group=user");
            service.AppendLine($"WorkingDirectory={gameWorkingDir}");
            service.AppendLine($"EnvironmentFile={envrionment}");

            service.AppendLine("StandardOutput=file:/tmp/gamehost.log");
            service.AppendLine("StandardError=inherit");
            service.AppendLine($"ExecStopPost=/bin/sh -c '[ -s {latestLogFile} ] && mv {latestLogFile} {appdata}/server-$(date +%%Y-%%m-%%d_%%H-%%M-%%S).log || true'");
    */
    private string _serverName = "gamehost";
    private string _serverDescription = "Gamehost default service.";
    private string? _execStart;
    private string? _workingDirectory;
    private string _execStartArg = "$BIN_ARGS";
    private readonly ILinuxCommand _linuxCommand;
    private readonly IAtomicFileSystem _atomicFileSystem;
    private readonly IPluginLocation _pluginLocation;

    public LinuxSystemdBuilderService(ILinuxCommand linuxCommand, IAtomicFileSystem atomicFileSystem, IPluginLocation pluginLocation)
    {
        _linuxCommand = linuxCommand;
        _atomicFileSystem = atomicFileSystem;
        _pluginLocation = pluginLocation;
    }

    public ILinuxSystemdBuilderService SetBinary(string bin, string overrideBinArg = "$BIN_ARGS")
    {
        _execStart = bin;
        _execStartArg = overrideBinArg;
        return this;
    }

    public ILinuxSystemdBuilderService OverrideWorkingDir(string workingDir)
    {
        _workingDirectory = workingDir;
        return this;
    }

    public ILinuxSystemdBuilderService OverrideServiceName(string serviceName)
    {
        _serverName = serviceName;
        return this;
    }

    public async Task SaveAsync(CancellationToken ct = default)
    {
        if (_execStart == default)
            throw new HostCodedException("ExecStartMissingException", "Missing SetBinary from service building consumer.");
        if (_workingDirectory == default)
            _workingDirectory = Path.GetDirectoryName(_execStart);

        var pathToEnvironmentFile = _pluginLocation.GetConfigFor(InstallationInfo.PLUGIN_MODULE_NAME, $"{_serverName}.env");
        if (!File.Exists(pathToEnvironmentFile))
            await _linuxCommand.BuildCommand($"install -o {InstallationInfo.USERNAME} -m 644 /dev/null {pathToEnvironmentFile}")
                .ExitCodeFailsWithCoded("EnvrionmentFileCreationException", "Failed to create environment file.")
                .ExecAsync(ct);

        var pathToLog = _pluginLocation.GetAppDataBase(InstallationInfo.PLUGIN_MODULE_NAME, "logs");
        var tmpLog = Pathf.CombineReadyFile([Pathf.DirectorySeparatorChar, "tmp", "gamehost", "logs"], $"{_serverName}.log");

        StringBuilder _service = new StringBuilder();
        _service.AppendLine($"[Unit]");
        _service.AppendLine($"Description={_serverDescription}");
        _service.AppendLine($"After=network-online.target");
        _service.AppendLine($"Wants=network-online.target");

        _service.AppendLine($"[Service]");
        _service.AppendLine($"Type=simple");
        _service.AppendLine($"User={InstallationInfo.USERNAME}");
        _service.AppendLine($"WorkingDirectory={_workingDirectory}");
        _service.AppendLine($"ExecStartPre=/bin/mkdir -p /tmp/gamehost/logs");
        _service.AppendLine($"ExecStart={_execStart} {_execStartArg}");
        _service.AppendLine($"StandardOutput=file:{tmpLog} ");
        _service.AppendLine($"StandardError=inherit");
        _service.AppendLine($"ExecStopPost=/bin/sh -c '[ -s {tmpLog} ] && mv {tmpLog} {pathToLog}/{_serverName}-$(date +%%Y-%%m-%%d_%%H-%%M-%%S).log || true'");
        _service.AppendLine($"Restart=on-failure");
        _service.AppendLine($"RestartSec=10");
        _service.AppendLine($"TimeoutStopSec=60");
        _service.AppendLine($"EnvironmentFile={pathToEnvironmentFile}");
        _service.AppendLine($"LimitNOFILE=65536");

        _service.AppendLine($"[Install]");
        _service.AppendLine($"WantedBy=multi-user.target");

        var pathTosystemd = Pathf.CombineReadyFile([Pathf.DirectorySeparatorChar, "etc", "systemd", "system"], $"{_serverName}.service");
        await _atomicFileSystem.WriteAtomicAsync(pathTosystemd, _service.ToString(), ct);

        await _linuxCommand.BuildCommand("systemctl daemon-reload")
            .ExitCodeFailsWithCoded("DaemonReloadFailedException", "Failed to reload daemon.")
            .ExecAsync(ct);

    }
}
