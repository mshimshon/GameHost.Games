using LunaticPanel.Core.Abstraction.Exceptions;
using System;

namespace GameHost.Games.Lib.Steam.Engine.Exceptions;

public class NoCachedCredentialsException : HostCodedException
{
    public NoCachedCredentialsException() : base(nameof(NoCachedCredentialsException), "Missing steam credential.")
    {
    }
}
