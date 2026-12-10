using System.Text;
using Spectre.Console;

namespace MyManager;

internal static class Program
{
    private const string DefaultPackFile = "pack.json";

    private static async Task<int> Main(string[] args)
    {
        // Spectre's default borders are box-drawing characters, so the console must speak
        // UTF-8. The BOM is suppressed to keep redirected output clean.
        try
        {
            Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        }
        catch (IOException)
        {
            // A host without a console cannot set an encoding; Spectre falls back to the default.
        }

        try
        {
            return await RunAsync(args);
        }
        catch (AppException ex)
        {
            Ui.Error(ex.Message);
            return ex.ExitCode;
        }
        catch (Exception ex)
        {
            Ui.Error($"unexpected failure: {ex.Message}");
            return ExitCodes.Failure;
        }
    }

    private static async Task<int> RunAsync(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return ExitCodes.Usage;
        }

        var processRunner = new ProcessRunner();
        var winget = new WingetRunner(processRunner);
        var bcu = new BcuRunner(processRunner, winget, AppContext.BaseDirectory);

        switch (args[0].ToLowerInvariant())
        {
            case "install":
                if (args.Length != 2)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await InstallAsync(winget, args[1]);

            case "upgrade":
                if (args.Length != 1)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await UpgradeAsync(winget);

            case "pack":
                if (args.Length > 2)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await PackAsync(winget, args.Length == 2 ? args[1] : DefaultPackFile);

            case "uninstall":
            {
                if (args.Length < 2)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                var (dryRun, allowSubstring, appName) = ParseUninstallArguments(args[1..]);
                return await UninstallAsync(bcu, appName, dryRun, allowSubstring);
            }

            case "help":
            case "-h":
            case "--help":
                PrintUsage();
                return ExitCodes.Success;

            case "--version":
                PrintVersion();
                return ExitCodes.Success;

            default:
                Ui.Error($"unknown command '{args[0]}'.");
                AnsiConsole.WriteLine();
                PrintUsage();
                return ExitCodes.Usage;
        }
    }

    private static async Task<int> InstallAsync(WingetRunner winget, string packageId)
    {
        if (!PackageId.IsValid(packageId))
        {
            Ui.Error($"'{packageId}' is not a valid winget package id.");
            return ExitCodes.Usage;
        }

        Ui.Info($"Installing {packageId} ...");
        if (!await winget.InstallAsync(packageId))
        {
            return ExitCodes.Failure;
        }

        Ui.Success($"{packageId} is installed.");
        return ExitCodes.Success;
    }

    private static async Task<int> UpgradeAsync(WingetRunner winget)
    {
        Ui.Info("Upgrading all winget packages ...");
        if (!await winget.UpgradeAllAsync())
        {
            return ExitCodes.Failure;
        }

        Ui.Success("Upgrade finished.");
        return ExitCodes.Success;
    }

    private static async Task<int> PackAsync(WingetRunner winget, string path)
    {
        var pack = await PackFile.LoadAsync(path);
        Ui.Info($"Installing {pack.Packages.Count} package(s) from '{path}'.");

        var results = new List<(string PackageId, bool Succeeded)>();
        for (var index = 0; index < pack.Packages.Count; index++)
        {
            var packageId = pack.Packages[index];
            Ui.Info($"[{index + 1}/{pack.Packages.Count}] Installing {packageId}");

            var succeeded = await winget.InstallAsync(packageId);
            results.Add((packageId, succeeded));
            Ui.Result(succeeded);
        }

        var failures = results.Count(result => !result.Succeeded);
        PrintPackSummary(path, results);

        return failures == 0 ? ExitCodes.Success : ExitCodes.Failure;
    }

    private static void PrintPackSummary(string path, IReadOnlyList<(string PackageId, bool Succeeded)> results)
    {
        var failures = results.Count(result => !result.Succeeded);

        var table = new Table()
            .Title($"Pack: {Markup.Escape(path)}");
        table.AddColumn("Package");
        table.AddColumn("Result");
        foreach (var (packageId, succeeded) in results)
        {
            table.AddRow(Markup.Escape(packageId), succeeded ? "[green]ok[/]" : "[red]failed[/]");
        }

        AnsiConsole.WriteLine();
        AnsiConsole.Write(table);

        if (failures == 0)
        {
            Ui.Success($"{results.Count} succeeded, 0 failed.");
        }
        else
        {
            Ui.Error($"{results.Count - failures} succeeded, {failures} failed.");
        }
    }

    private static async Task<int> UninstallAsync(
        BcuRunner bcu,
        string appName,
        bool dryRun,
        bool allowSubstring)
    {
        appName = appName.Trim();
        if (appName.Length == 0)
        {
            Ui.Error("application name cannot be empty.");
            return ExitCodes.Usage;
        }

        return await bcu.UninstallAsync(appName, dryRun, allowSubstring)
            ? ExitCodes.Success
            : ExitCodes.Failure;
    }

    private static (bool DryRun, bool AllowSubstring, string AppName) ParseUninstallArguments(
        IReadOnlyList<string> args)
    {
        var dryRun = false;
        var allowSubstring = false;
        var name = new List<string>();
        foreach (var argument in args)
        {
            if (argument.Equals("--dry-run", StringComparison.OrdinalIgnoreCase))
            {
                dryRun = true;
            }
            else if (argument.Equals("--any", StringComparison.OrdinalIgnoreCase))
            {
                allowSubstring = true;
            }
            else
            {
                name.Add(argument);
            }
        }

        return (dryRun, allowSubstring, string.Join(' ', name));
    }

    private static void PrintVersion()
    {
        var version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "unknown";
        AnsiConsole.MarkupLine($"[bold]mymanager[/] [grey]{version}[/]");
    }

    private static void PrintUsage()
    {
        PrintVersion();
        AnsiConsole.MarkupLine("[grey]Silent Windows software manager[/]");
        AnsiConsole.WriteLine();

        (string Syntax, string Description)[] commands =
        {
            ("install <winget-id>", "Install one package silently."),
            ("upgrade", "Upgrade all packages silently."),
            ("pack [json_path]", "Install the packages from a pack file."),
            ("uninstall <app_name>", "Uninstall an app and clean leftovers with BCU."),
            ("help", "Show this help."),
            ("--version", "Show the version."),
        };

        foreach (var (syntax, description) in commands)
        {
            AnsiConsole.WriteLine($"  mymanager {syntax.PadRight(20)}  {description}");
        }

        AnsiConsole.WriteLine();
        AnsiConsole.WriteLine("uninstall options: --dry-run (preview), --any (substring match)");
        AnsiConsole.WriteLine("Exit codes: 0 success, 1 usage, 2 failure, 3 missing tool or file");
    }
}
