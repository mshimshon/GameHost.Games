using LunaticPanel.Core.Abstraction.Exceptions;
using System;

namespace GameHost.Games.Lib.Steam.Engine.Exceptions;

public class FailedToReadCachedCredentialException : HostCodedException
{
    public FailedToReadCachedCredentialException() : base(nameof(FailedToReadCachedCredentialException), "Couldn't decrypt steadm cached credential.")
    {
    }
}
