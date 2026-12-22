namespace GameHost.Games.Lib.Installation.Exceptions;

public class ManifestNotFoundException : Exception
{
    public ManifestNotFoundException() : base($"{InstallationConfiguration.MANIFEST_FILENAME} was not found")
    {
    }
}
