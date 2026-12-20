using LunaticPanel.Core.Abstraction.Exceptions;
using LunaticPanel.Core.Abstraction.Extensions;
using System;
using System.Text;
using System.Xml.Linq;

namespace GameHost.Games.Lib.Installation.Providers;

public sealed class LinuxServiceBuilderProvider : ILinuxServiceBuilder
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
    public LinuxServiceBuilderProvider()
    {

    }

    public ILinuxServiceBuilder SetBinary(string bin, string overrideBinArg = "$BIN_ARGS")
    {
        _execStart = bin;
        _execStartArg = overrideBinArg;
        return this;
    }

    public ILinuxServiceBuilder SetWorkingDir(string workingDir)
    {
        _workingDirectory = workingDir;
        return this;
    }

    public ILinuxServiceBuilder OverrideServiceName(string serviceName)
    {
        _serverName = serviceName;
        return this;
    }

    public void Save()
    {
        if (_execStart == default)
            throw new HostCodedException("ExecStartMissingException", "Missing SetBinary from service building consumer.");
        if (_workingDirectory == default)
            throw new HostCodedException("WorkingDirMissingException", "Missing SetWorkingDir from service building consumer.");
        var pathToLog = Pathf.CombineReady("var", "lib", "lunaticpanel", "plugins", "gamehost", "logs");
        var tmpLog = Pathf.CombineReadyFile(["tmp", "gamehost", "logs"], $"{_serverName}.log");

        StringBuilder _service = new StringBuilder();
        _service.AppendLine($"[Unit]");
        _service.AppendLine($"Description={_serverDescription}");
        _service.AppendLine($"After=network-online.target");
        _service.AppendLine($"Wants=network-online.target");

        _service.AppendLine($"[Service]");
        _service.AppendLine($"Type=simple");
        _service.AppendLine($"User=lgsm");
        _service.AppendLine($"WorkingDirectory=lgsm");
        _service.AppendLine($"ExecStartPre=/bin/mkdir -p /tmp/gamehost/logs");
        _service.AppendLine($"ExecStart={_execStart} {_execStartArg}");
        _service.AppendLine($"StandardOutput=file:{tmpLog} ");
        _service.AppendLine($"StandardError=inherit");
        _service.AppendLine($"ExecStopPost=/bin/sh -c '[ -s {tmpLog} ] && mv {tmpLog} {pathToLog}/{_serverName}-$(date +%%Y-%%m-%%d_%%H-%%M-%%S).log || true'");
        _service.AppendLine($"Restart=on-failure");
        _service.AppendLine($"RestartSec=10");
        _service.AppendLine($"TimeoutStopSec=60");
        _service.AppendLine($"LimitNOFILE=65536");

        _service.AppendLine($"[Install]");
        _service.AppendLine($"WantedBy=multi-user.target");

    }
}
