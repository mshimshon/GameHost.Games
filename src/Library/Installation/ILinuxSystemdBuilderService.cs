using System;

namespace GameHost.Games.Lib.Installation;

public interface ILinuxSystemdBuilderService
{
    ILinuxSystemdBuilderService SetBinary(string bin, string overrideBinArg = "$BIN_ARGS");
    ILinuxSystemdBuilderService OverrideWorkingDir(string workingDir);
    ILinuxSystemdBuilderService OverrideServiceName(string serviceName);
    Task SaveAsync(CancellationToken ct = default);

}
