namespace MyManager;

internal static class BcuLocator
{
    public const string ExecutableName = "BCU-console.exe";
    private const string InstallFolderName = "BCUninstaller";

    /// <summary>Finds BCU-console next to the executable first, then in the default install folder.</summary>
    public static string? Locate(string baseDirectory)
    {
        var packagedWithApp = Path.Combine(baseDirectory, "BCU", ExecutableName);
        if (File.Exists(packagedWithApp))
        {
            return packagedWithApp;
        }

        var installedWithWinget = DefaultExecutablePath();
        return File.Exists(installedWithWinget) ? installedWithWinget : null;
    }

    public static string DefaultExecutablePath()
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        return Path.Combine(programFiles, InstallFolderName, ExecutableName);
    }
}
