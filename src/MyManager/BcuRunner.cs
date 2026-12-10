using Spectre.Console;

namespace MyManager;

internal sealed class BcuRunner
{
    private const string BcuPackageId = "Klocman.BulkCrapUninstaller";

    private static readonly TimeSpan ListTimeout = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan DryRunTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan UninstallTimeout = TimeSpan.FromMinutes(60);

    private readonly IProcessRunner _processRunner;
    private readonly WingetRunner _winget;
    private readonly string _baseDirectory;
    private readonly Func<string, string?> _locate;
    private readonly Func<bool> _isInteractive;

    public BcuRunner(
        IProcessRunner processRunner,
        WingetRunner winget,
        string baseDirectory,
        Func<string, string?>? locate = null,
        Func<bool>? isInteractive = null)
    {
        _processRunner = processRunner;
        _winget = winget;
        _baseDirectory = baseDirectory;
        _locate = locate ?? BcuLocator.Locate;
        _isInteractive = isInteractive ?? (() => !Console.IsInputRedirected);
    }

    /// <summary>
    /// Uninstalls the installed application whose display name matches <paramref name="appName"/>,
    /// using BCU-console with leftover cleanup. <paramref name="dryRun"/> simulates the uninstall
    /// and removes nothing, and <paramref name="allowSubstring"/> enables case-insensitive
    /// substring matching when no exact display name matches. Returns false when BCU reports a
    /// failure, and throws <see cref="AppException"/> with <see cref="ExitCodes.EnvironmentError"/>
    /// when BCU is unavailable or cannot be installed.
    /// </summary>
    public async Task<bool> UninstallAsync(string appName, bool dryRun = false, bool allowSubstring = false)
    {
        var executable = await EnsureAvailableAsync();
        var installed = await ListInstalledAsync(executable);
        var target = SelectTarget(appName, AppNameMatcher.Find(installed, appName, allowSubstring), allowSubstring);
        if (target is null)
        {
            return false;
        }

        var listPath = UninstallListWriter.Write(target.DisplayName, Path.GetTempPath());
        try
        {
            var arguments = new List<string> { "uninstall", listPath, "/Q", "/U", "/J=VeryGood" };
            if (dryRun)
            {
                arguments.Add("/N");
            }

            Ui.Info(dryRun
                ? $"Dry run: checking what BCU would uninstall for '{target.DisplayName}'."
                : $"Uninstalling '{target.DisplayName}' with BCU (quiet, unattended, leftover cleanup).");

            var result = await _processRunner.RunAsync(
                executable,
                arguments,
                captureOutput: false,
                dryRun ? DryRunTimeout : UninstallTimeout);

            if (result.ExitCode == ExitCodes.Success)
            {
                if (dryRun)
                {
                    Ui.Success($"Dry run: '{target.DisplayName}' would be uninstalled.");
                    return true;
                }

                if (await IsStillInstalledAsync(executable, target.DisplayName))
                {
                    Ui.Error($"BCU reported success, but '{target.DisplayName}' is still installed.");
                    return false;
                }

                Ui.Success($"'{target.DisplayName}' was uninstalled.");
                return true;
            }

            if (result.ExitCode == 1223)
            {
                Ui.Error("the BCU uninstall was cancelled.");
            }
            else if (dryRun && result.ExitCode == 1)
            {
                Ui.Error("the BCU dry run matched no applications.");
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

    private async Task<string> EnsureAvailableAsync()
    {
        var executable = _locate(_baseDirectory);
        if (executable is not null)
        {
            return executable;
        }

        Ui.Info("BCU-console.exe was not found next to the executable or in the default BCUninstaller folder.");
        if (!_isInteractive())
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
                throw new AppException(
                    "BCU is required to uninstall applications.",
                    ExitCodes.EnvironmentError);
            }
        }

        if (!await _winget.InstallAsync(BcuPackageId))
        {
            throw new AppException(
                "Bulk Crap Uninstaller could not be installed.",
                ExitCodes.EnvironmentError);
        }

        executable = _locate(_baseDirectory);
        if (executable is null)
        {
            throw new AppException(
                $"{BcuLocator.ExecutableName} is still missing after installation. " +
                $"Expected it in '{BcuLocator.DefaultExecutablePath()}'.",
                ExitCodes.EnvironmentError);
        }

        return executable;
    }

    private async Task<IReadOnlyList<BcuApplication>> ListInstalledAsync(string executable)
    {
        var result = await _processRunner.RunAsync(
            executable,
            new[] { "list", "/Q", "/U", "/F=json" },
            captureOutput: true,
            ListTimeout);

        if (result.ExitCode != ExitCodes.Success)
        {
            if (result.StandardError.Length > 0)
            {
                Ui.ExternalError(result.StandardError.TrimEnd());
            }

            throw new AppException(
                $"BCU-console could not list installed applications (exit code {result.ExitCode}).",
                ExitCodes.Failure);
        }

        return BcuApplicationList.Parse(result.StandardOutput);
    }

    private BcuApplication? SelectTarget(
        string appName,
        IReadOnlyList<BcuApplication> matches,
        bool allowSubstring)
    {
        if (matches.Count == 0)
        {
            Ui.Error(allowSubstring
                ? $"no installed application matches '{appName}'."
                : $"no installed application exactly matches '{appName}'.");
            if (!allowSubstring)
            {
                Ui.Info("Use --any to allow a case-insensitive substring match.");
            }

            Ui.Info("Run 'BCU-console list' to see the display names of installed applications.");
            return null;
        }

        if (matches.Count == 1)
        {
            return matches[0];
        }

        if (!_isInteractive())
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

    internal static string Describe(BcuApplication application) =>
        Markup.Escape(
            $"{application.DisplayName} " +
            $"({application.Publisher ?? "unknown publisher"}, version {application.DisplayVersion ?? "unknown"})");

    private async Task<bool> IsStillInstalledAsync(string executable, string displayName)
    {
        var installed = await ListInstalledAsync(executable);
        return installed.Any(application =>
            string.Equals(application.DisplayName, displayName, StringComparison.OrdinalIgnoreCase));
    }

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
