using Spectre.Console;

namespace MyManager;

internal sealed class BcuRunner
{
    private const string BcuPackageId = "Klocman.BulkCrapUninstaller";

    private readonly IProcessRunner _processRunner;
    private readonly WingetRunner _winget;
    private readonly string _baseDirectory;

    public BcuRunner(IProcessRunner processRunner, WingetRunner winget, string baseDirectory)
    {
        _processRunner = processRunner;
        _winget = winget;
        _baseDirectory = baseDirectory;
    }

    /// <summary>
    /// Uninstalls the installed application whose display name matches <paramref name="appName"/>,
    /// using BCU-console in unattended mode with leftover cleanup. Returns false on failure.
    /// </summary>
    public async Task<bool> UninstallAsync(string appName)
    {
        var executable = await EnsureAvailableAsync();
        if (executable is null)
        {
            return false;
        }

        var installed = await ListInstalledAsync(executable);
        var target = SelectTarget(appName, AppNameMatcher.Find(installed, appName));
        if (target is null)
        {
            return false;
        }

        var listPath = UninstallListWriter.Write(target.DisplayName, Path.GetTempPath());
        try
        {
            Ui.Info($"Uninstalling '{target.DisplayName}' with BCU (quiet, unattended, leftover cleanup).");
            var result = await _processRunner.RunAsync(
                executable,
                new[] { "uninstall", listPath, "/Q", "/U", "/J=VeryGood" },
                captureOutput: false);

            if (result.ExitCode == ExitCodes.Success)
            {
                Ui.Success($"'{target.DisplayName}' was uninstalled.");
                return true;
            }

            if (result.ExitCode == 1223)
            {
                Ui.Error("the BCU uninstall was cancelled.");
            }
            else
            {
                Ui.Error($"BCU-console uninstall failed with exit code {result.ExitCode}.");
            }

            return false;
        }
        finally
        {
            TryDeleteTemporaryList(listPath);
        }
    }

    private async Task<string?> EnsureAvailableAsync()
    {
        var executable = BcuLocator.Locate(_baseDirectory);
        if (executable is not null)
        {
            return executable;
        }

        Ui.Info("BCU-console.exe was not found next to the executable or in the default BCUninstaller folder.");
        if (Console.IsInputRedirected)
        {
            Ui.Info("No interactive input is available, so BCU is installed with winget automatically.");
        }
        else
        {
            var install = AnsiConsole.Prompt(
                new ConfirmationPrompt($"Install Bulk Crap Uninstaller with winget (id {BcuPackageId})?")
                {
                    DefaultValue = true,
                });
            if (!install)
            {
                Ui.Error("BCU is required to uninstall applications.");
                return null;
            }
        }

        if (!await _winget.InstallAsync(BcuPackageId))
        {
            Ui.Error("Bulk Crap Uninstaller could not be installed.");
            return null;
        }

        executable = BcuLocator.Locate(_baseDirectory);
        if (executable is null)
        {
            Ui.Error(
                $"{BcuLocator.ExecutableName} is still missing after installation. " +
                $"Expected it in '{BcuLocator.DefaultExecutablePath()}'.");
        }

        return executable;
    }

    private async Task<IReadOnlyList<BcuApplication>> ListInstalledAsync(string executable)
    {
        var result = await _processRunner.RunAsync(
            executable,
            new[] { "list", "/Q", "/U", "/F=json" },
            captureOutput: true);

        if (result.ExitCode != ExitCodes.Success)
        {
            if (result.StandardError.Length > 0)
            {
                Console.Error.WriteLine(result.StandardError.TrimEnd());
            }

            throw new AppException(
                $"BCU-console could not list installed applications (exit code {result.ExitCode}).",
                ExitCodes.Failure);
        }

        return BcuApplicationList.Parse(result.StandardOutput);
    }

    private static BcuApplication? SelectTarget(string appName, IReadOnlyList<BcuApplication> matches)
    {
        if (matches.Count == 0)
        {
            Ui.Error($"no installed application matches '{appName}'.");
            Ui.Info("Run 'BCU-console list' to see the display names of installed applications.");
            return null;
        }

        if (matches.Count == 1)
        {
            return matches[0];
        }

        if (Console.IsInputRedirected)
        {
            Ui.Error("the application name is ambiguous and no interactive input is available.");
            Ui.Info("Use a more specific name and try again.");
            return null;
        }

        return AnsiConsole.Prompt(
            new SelectionPrompt<BcuApplication>()
                .Title("Multiple installed applications match:")
                .UseConverter(Describe)
                .AddChoices(matches));
    }

    private static string Describe(BcuApplication application) =>
        $"{application.DisplayName} " +
        $"({application.Publisher ?? "unknown publisher"}, version {application.DisplayVersion ?? "unknown"})";

    private static void TryDeleteTemporaryList(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Ui.Warning($"could not delete temporary uninstall list '{path}': {ex.Message}");
        }
    }
}
