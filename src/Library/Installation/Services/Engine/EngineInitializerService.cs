using GameHost.Games.Lib.Installation.Exceptions;
using GameHost.Games.Lib.Installation.Extensions;
using GameHost.Games.Lib.Installation.Payloads.Responses;
using GameHost.Keys.Features;
using LunaticPanel.Core.Abstraction.Extensions;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using LunaticPanel.Core.Utils.Abstraction.LinuxCommand;
using LunaticPanel.Core.Abstraction.Plugin;
using LunaticPanel.Core.Utils.Abstraction.IO;
using System.Text.Json;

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
        var ensurePermissionSet = await _linuxCommand
            .BuildCommand($"[ $(stat -c %u /home/{BaseInfo.USERNAME}) -eq $(id -u {BaseInfo.USERNAME}) ]")
            .AndCommand($"[ $(stat -c %g /home/lgsm) -eq $(id -g {BaseInfo.USERNAME}) ] ")
            .OrCommand($"chown -R {BaseInfo.USERNAME}:{BaseInfo.USERNAME} /home/{BaseInfo.USERNAME}")
            .ExecAsync();
        if (ensurePermissionSet.Failed) throw new PermissionSetFailedException();
        bool isUsernameCreated = await _linuxCommand.CheckUsernameExistCommand().ExecPayloadAsync<bool>(ct);
        if (!isUsernameCreated)
        {
            var resultUsercreate = await _linuxCommand
            .BuildCommand($"adduser --home --system --shell /usr/sbin/nologin {BaseInfo.USERNAME} ")
            .ExecAsync();
            if (resultUsercreate.Failed)
                throw new CreateUsernameFailedException(resultUsercreate.StandardError);
        }
        var resultDepInstall = await _linuxCommand
        .BuildCommand($"dpkg --add-architecture i386")
        .AndCommand($"apt-get install -y {string.Join(' ', BaseInfo.SystemDependencies)}")
        .ExecAsync();
        if (resultDepInstall.Failed)
            throw new InstallDependenciesFailedException(resultDepInstall.StandardError);
    }
}
