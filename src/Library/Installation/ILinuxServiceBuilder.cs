using GameHost.Games.Lib.Installation.Providers;
using System;

namespace GameHost.Games.Lib.Installation;

public interface ILinuxServiceBuilder
{

    public static ILinuxServiceBuilder Create() => new LinuxServiceBuilderProvider();
}
