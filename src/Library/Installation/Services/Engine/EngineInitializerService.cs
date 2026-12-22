using GameHost.Games.Lib.Installation.Exceptions;
using GameHost.Games.Lib.Installation.Payloads.Responses;
using GameHost.Keys.Features;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using System.Text.Json;
using GameHost.Games.Lib.Common.Extensions;

namespace GameHost.Games.Lib.Installation.Services.Engine;

internal sealed class EngineInitializerService : IEngineInitializerService
{
    private readonly ILinuxCommand _linuxCommand;
    private readonly IAtomicFileSystem _atomicFileSystem;
    private readonly IPluginSystemLocation _pluginSystemLocation;
    private readonly IMetadataService _metadataService;

    public EngineInitializerService(ILinuxCommand linuxCommand, IAtomicFileSystem atomicFileSystem, IPluginLocation pluginLocation, IMetadataService metadataService)
    {
        _linuxCommand = linuxCommand;
        _atomicFileSystem = atomicFileSystem;
        _pluginSystemLocation = pluginLocation;
        _metadataService = metadataService;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        string identityFile = _pluginSystemLocation.GetConfigFor(LinuxGameServerKeys.MODULE_NAME, LinuxGameServerKeys.SERVER_MANIFEST_FILE);
        var manifest = await _metadataService.GetManifestAsync(ct);
        var identityContent = new ServerIdentityResponse()
        {
            DisplayName = manifest.DisplayName,
            Id = manifest.Id
        };
        var identityContentJson = JsonSerializer.Serialize(identityContent, JsonCommonExt.Options);
        await _atomicFileSystem.WriteAtomicAsync(identityFile, identityContentJson, ct);

        bool isUsernameCreated = await _linuxCommand.CheckUsernameExistCommand(InstallationConfiguration.USERNAME).ExecPayloadAsync<bool>(ct);
        if (!isUsernameCreated)
        {
            var resultUsercreate = await _linuxCommand
            .BuildCommand($"adduser --home /home/{InstallationConfiguration.USERNAME} --system --shell /usr/sbin/nologin {InstallationConfiguration.USERNAME} ")
            .ExecAsync();
            if (resultUsercreate.Failed)
                throw new CreateUsernameFailedException(resultUsercreate.StandardError);
        }
        var ensurePermissionSet = await _linuxCommand
            .BuildCommand($"[ $(stat -c %u /home/{InstallationConfiguration.USERNAME}) -eq $(id -u {InstallationConfiguration.USERNAME}) ]")
            .AndCommand($"[ $(stat -c %g /home/{InstallationConfiguration.USERNAME}) -eq $(id -g {InstallationConfiguration.USERNAME}) ] ")
            .OrCommand($"chown -R {InstallationConfiguration.USERNAME}:{InstallationConfiguration.USERNAME} /home/{InstallationConfiguration.USERNAME}")
            .ExecAsync();
        if (ensurePermissionSet.Failed) throw new PermissionSetFailedException();
        var resultDepInstall = await _linuxCommand
        .BuildCommand($"dpkg --add-architecture i386")
        .AndCommand($"apt-get install -y {string.Join(' ', InstallationConfiguration.SystemDependencies)}")
        .ExecAsync();
        if (resultDepInstall.Failed)
            throw new InstallDependenciesFailedException(resultDepInstall.StandardError);
    }
}
