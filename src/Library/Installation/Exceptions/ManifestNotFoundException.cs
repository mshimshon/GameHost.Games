namespace GameHost.Games.Lib.Installation.Exceptions;

public class ManifestNotFoundException : Exception
{
    public ManifestNotFoundException() : base($"{InstallationInfo.MANIFEST_FILENAME} was not found")
    {
    }
}
