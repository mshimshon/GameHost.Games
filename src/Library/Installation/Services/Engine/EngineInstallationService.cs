using GameHost.Keys.Features;
using GameHost.Games.Lib.Installation.Payloads.Responses;
using GameHost.Games.Lib.Installation.Exceptions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using System.Text.Json;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Utils.Abstraction.Logging;
using GameHost.Games.Lib.Installation.Payloads.LinuxServices;
using System.Text;

namespace GameHost.Games.Lib.Installation.Services.Engine;

internal class EngineInstallationService : IEngineInstallation
{
    private readonly IServerInstallation _serverInstallation;
    private readonly IAtomicFileSystem _safeFileWriter;
    private readonly IPluginSystemLocation _pluginSystemLocation;
    private readonly IEngineInitializerService _engineInitializerService;
    private readonly IMetadataService _metadataService;
    private readonly string _installProgressFile;

    public EngineInstallationService(IServerInstallation serverInstallation,
        IAtomicFileSystem safeFileWriter,
        IPluginLocation pluginLocation,
        IEngineInitializerService engineInitializerService,
        IMetadataService metadataService)
    {
        _safeFileWriter = safeFileWriter;
        _serverInstallation = serverInstallation;
        _pluginSystemLocation = pluginLocation;
        _engineInitializerService = engineInitializerService;
        _metadataService = metadataService;
        _installProgressFile = _pluginSystemLocation.GetConfigFor(LinuxGameServerKeys.MODULE_NAME, LinuxGameServerKeys.SERVER_INSTALL_PROGRESS_FILE);
    }


    private async Task WriteProgressFile(InstallationProgressResponse next, CancellationToken ct = default)
    {
        string toWriteJson = JsonSerializer.Serialize(next, JsonCommonExt.Options);
        if (ct.IsCancellationRequested) return;
        await _safeFileWriter.WriteAtomicAsync(_installProgressFile, toWriteJson);
    }


    public async Task InstallAsync(Func<string, CancellationToken, Task> updateProgressStatus, CancellationToken ct = default)
    {
        Lock _lock = new();
        string installStateFile = _pluginSystemLocation.GetConfigFor(LinuxGameServerKeys.MODULE_NAME, LinuxGameServerKeys.SERVER_INSTALL_STATE_FILE);
        if (File.Exists(installStateFile))
            throw new ServerAlreadyInstalledException();
        _pluginSystemLocation.GetConfigFor(LinuxGameServerKeys.MODULE_NAME, LinuxGameServerKeys.SERVER_INSTALL_PROGRESS_FILE);
        var manifest = await _metadataService.GetManifestAsync(ct);
        InstallationProgressResponse? nextProgressStatus = default;

        var progress = new InstallationProgressResponse()
        {
            CurrentStep = $"Installing {manifest.DisplayName}...", // TODO: LOCALIZe
            DisplayName = manifest.DisplayName,
            Id = manifest.Id,
            IsInstalling = true
        };
        bool isProgressReportBusy = false;
        var drainCts = new CancellationTokenSource();
        var writeProgress = async () =>
        {
            lock (_lock)
            {
                if (isProgressReportBusy) return;
                isProgressReportBusy = true;
            }

            do
            {
                if (nextProgressStatus == default) break;
                var next = nextProgressStatus;
                nextProgressStatus = default;
                try
                {
                    await WriteProgressFile(next, drainCts.Token);
                    await Task.Delay(50);
                }
                catch (System.Exception ex)
                {
                    CrazyReportConsole.ReportErrorException(ex.Message, ex);
                }

            } while (nextProgressStatus != default && !drainCts.IsCancellationRequested);
            lock (_lock)
                isProgressReportBusy = false;
        };
        try
        {
            string json = JsonSerializer.Serialize(progress, JsonCommonExt.Options);
            await _serverInstallation.InstallAsync(async (status, token) =>
            {
                lock (_lock)
                {
                    nextProgressStatus = progress with
                    {
                        CurrentStep = status
                    };
                    if (isProgressReportBusy) return;
                }
                _ = writeProgress();

            }, ct);
            drainCts.Cancel();
            var installState = new InstallationStateResponse()
            {
                Id = manifest.Id,
                InstallDate = DateTime.UtcNow
            };
            string installStateJson = JsonSerializer.Serialize(installState, JsonCommonExt.Options);
            await _safeFileWriter.WriteAtomicAsync(installStateFile, installStateJson);
            File.Delete(_installProgressFile);
            await PostInstallAsync();

        }
        catch
        {
            drainCts.Cancel();
            progress = progress with
            {
                CurrentStep = $"Failed to Install {manifest.DisplayName}", // TODO: LOCALIZe
                IsInstalling = false,
                FailureReason = "Failed to install the game server check log." // TODO: LOCALIZe
            };
            string json = JsonSerializer.Serialize(progress, JsonCommonExt.Options);
            await _safeFileWriter.WriteAtomicAsync(_installProgressFile, json);

            throw;
        }

    }
    public Task<ServerUpdateResponse?> CheckUpdateAsync(CancellationToken ct = default) => _serverInstallation.CheckUpdateAsync(ct);
    public Task UpdateAsync(Func<string, CancellationToken, Task> updateProgressStatus, CancellationToken ct = default) => _serverInstallation.UpdateAsync(updateProgressStatus, ct);
    public Task<VersionResponse?> GetVersionAsync(CancellationToken ct = default) => _serverInstallation.GetVersionAsync(ct);
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        await _engineInitializerService.InitializeAsync(ct);
        await _serverInstallation.InitializeAsync(ct);

    }

    public async Task PostInstallAsync(CancellationToken ct = default)
    {
        CreateService();
        // ServerIdentityResponse
        await _serverInstallation.PostInstallAsync(ct);
    }

    public string GetGameBin() => _serverInstallation.GetGameBin();


    public void CreateService()
    {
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

    }

    public async Task InstallServiceAsync(CancellationToken ct = default)
    {
        await _serverInstallation.InstallServiceAsync(ct);

    }
}
