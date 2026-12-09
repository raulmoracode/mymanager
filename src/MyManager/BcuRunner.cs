using System.Text.Json;
using System.Xml.Linq;

namespace MyManager;

internal sealed class BcuRunner
{
    private const string BcuPackageId = "Klocman.BulkCrapUninstaller";
    private const string ExecutableName = "BCU-console.exe";
    private const string InstallFolderName = "BCUninstaller";

    private static readonly JsonSerializerOptions ListJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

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
        var target = SelectTarget(appName, installed);
        if (target is null)
        {
            return false;
        }

        var listPath = WriteUninstallList(target.DisplayName);
        try
        {
            Console.WriteLine($"Uninstalling '{target.DisplayName}' with BCU (quiet, unattended, leftover cleanup).");
            var result = await ProcessRunner.RunAsync(
                executable,
                new[] { "uninstall", listPath, "/Q", "/U", "/J=VeryGood" },
                captureOutput: false);

            if (result.ExitCode == ExitCodes.Success)
            {
                Console.WriteLine($"'{target.DisplayName}' was uninstalled.");
                return true;
            }

            if (result.ExitCode == 1223)
            {
                Console.Error.WriteLine("error: the BCU uninstall was cancelled.");
            }
            else
            {
                Console.Error.WriteLine($"error: BCU-console uninstall failed with exit code {result.ExitCode}.");
            }

            return false;
        }
        finally
        {
            TryDeleteTemporaryList(listPath);
        }
    }

    private static async Task<string?> EnsureAvailableAsync()
    {
        var executable = LocateExecutable();
        if (executable is not null)
        {
            return executable;
        }

        Console.WriteLine("BCU-console.exe was not found next to the executable or in the default BCUninstaller folder.");
        if (Console.IsInputRedirected)
        {
            Console.WriteLine($"No interactive input is available, so BCU is installed with winget automatically.");
        }
        else
        {
            Console.Write($"Install Bulk Crap Uninstaller with winget (id {BcuPackageId})? [Y/n] ");
            var answer = Console.ReadLine()?.Trim();
            var declined = answer is { Length: > 0 }
                && !answer.Equals("y", StringComparison.OrdinalIgnoreCase)
                && !answer.Equals("yes", StringComparison.OrdinalIgnoreCase);
            if (declined)
            {
                Console.Error.WriteLine("error: BCU is required to uninstall applications.");
                return null;
            }
        }

        var winget = new WingetRunner();
        if (!await winget.InstallAsync(BcuPackageId))
        {
            Console.Error.WriteLine("error: Bulk Crap Uninstaller could not be installed.");
            return null;
        }

        executable = LocateExecutable();
        if (executable is null)
        {
            Console.Error.WriteLine(
                $"error: {ExecutableName} is still missing after installation. Expected it in '{DefaultExecutablePath()}'.");
        }

        return executable;
    }

    private static string? LocateExecutable()
    {
        var packagedWithApp = Path.Combine(AppContext.BaseDirectory, "BCU", ExecutableName);
        if (File.Exists(packagedWithApp))
        {
            return packagedWithApp;
        }

        var installedWithWinget = DefaultExecutablePath();
        return File.Exists(installedWithWinget) ? installedWithWinget : null;
    }

    private static string DefaultExecutablePath()
    {
        var programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        return Path.Combine(programFiles, InstallFolderName, ExecutableName);
    }

    private static async Task<IReadOnlyList<InstalledApp>> ListInstalledAsync(string executable)
    {
        var result = await ProcessRunner.RunAsync(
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

        List<BcuApplication>? applications;
        try
        {
            // With /F=json BCU writes progress to stderr, so stdout holds only the JSON array.
            applications = JsonSerializer.Deserialize<List<BcuApplication>>(result.StandardOutput, ListJsonOptions);
        }
        catch (JsonException ex)
        {
            throw new AppException(
                $"the application list returned by BCU-console could not be read: {ex.Message}",
                ExitCodes.Failure);
        }

        if (applications is null)
        {
            return new List<InstalledApp>();
        }

        return applications
            .Where(application => !string.IsNullOrWhiteSpace(application.DisplayName))
            .Select(application => new InstalledApp(
                application.DisplayName!.Trim(),
                application.Publisher,
                application.DisplayVersion))
            .ToList();
    }

    private static InstalledApp? SelectTarget(string appName, IReadOnlyList<InstalledApp> installed)
    {
        var matches = installed
            .Where(application => string.Equals(application.DisplayName, appName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (matches.Count == 0)
        {
            matches = installed
                .Where(application => application.DisplayName.Contains(appName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (matches.Count == 0)
        {
            Console.Error.WriteLine($"error: no installed application matches '{appName}'.");
            Console.Error.WriteLine("Run 'BCU-console list' to see the display names of installed applications.");
            return null;
        }

        return matches.Count == 1 ? matches[0] : PromptForMatch(matches);
    }

    private static InstalledApp? PromptForMatch(IReadOnlyList<InstalledApp> matches)
    {
        Console.WriteLine("Multiple installed applications match:");
        for (var index = 0; index < matches.Count; index++)
        {
            var application = matches[index];
            Console.WriteLine(
                $"  {index + 1}. {application.DisplayName} " +
                $"({application.Publisher ?? "unknown publisher"}, version {application.DisplayVersion ?? "unknown"})");
        }

        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("error: the application name is ambiguous and no interactive input is available.");
            Console.Error.WriteLine("Use a more specific name and try again.");
            return null;
        }

        while (true)
        {
            Console.Write($"Select 1-{matches.Count}: ");
            var input = Console.ReadLine();
            if (input is null)
            {
                Console.Error.WriteLine("error: no selection was made.");
                return null;
            }

            if (int.TryParse(input.Trim(), out var choice) && choice >= 1 && choice <= matches.Count)
            {
                return matches[choice - 1];
            }

            Console.WriteLine("Invalid selection.");
        }
    }

    /// <summary>
    /// BCU-console only uninstalls from a .bcul uninstall list file, so the resolved display name
    /// is written as an exact-match filter using the XML shape BCUninstaller serializes.
    /// </summary>
    private static string WriteUninstallList(string displayName)
    {
        var path = Path.Combine(Path.GetTempPath(), $"mymanager-{Guid.NewGuid():N}.bcul");
        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("UninstallList",
                new XElement("Filters",
                    new XElement("Filter",
                        new XElement("Name", $"mymanager: {displayName}"),
                        new XElement("Exclude", "false"),
                        new XElement("ComparisonEntries",
                            new XElement("FilterCondition",
                                new XElement("InvertResults", "false"),
                                new XElement("ComparisonMethod", "Equals"),
                                new XElement("FilterText", displayName),
                                new XElement("TargetPropertyId", "DisplayName"),
                                new XElement("Enabled", "true"))),
                        new XElement("Enabled", "true"))),
                new XElement("Enabled", "true")));

        document.Save(path);
        return path;
    }

    private static void TryDeleteTemporaryList(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"warning: could not delete temporary uninstall list '{path}': {ex.Message}");
        }
    }

    private sealed class BcuApplication
    {
        public string? DisplayName { get; set; }

        public string? DisplayVersion { get; set; }

        public string? Publisher { get; set; }
    }

    private sealed record InstalledApp(string DisplayName, string? Publisher, string? DisplayVersion);
}
