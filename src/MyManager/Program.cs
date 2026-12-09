using System.Text.Json;

namespace MyManager;

internal static class Program
{
    private const string DefaultPackFile = "pack.json";

    private static readonly JsonSerializerOptions PackJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private static async Task<int> Main(string[] args)
    {
        try
        {
            return await RunAsync(args);
        }
        catch (AppException ex)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return ex.ExitCode;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"error: unexpected failure: {ex.Message}");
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

        switch (args[0].ToLowerInvariant())
        {
            case "install":
                if (args.Length != 2)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await InstallAsync(args[1]);

            case "upgrade":
                if (args.Length != 1)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await UpgradeAsync();

            case "pack":
                if (args.Length > 2)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await PackAsync(args.Length == 2 ? args[1] : DefaultPackFile);

            case "uninstall":
                if (args.Length < 2)
                {
                    PrintUsage();
                    return ExitCodes.Usage;
                }

                return await UninstallAsync(string.Join(' ', args[1..]));

            case "help":
            case "-h":
            case "--help":
                PrintUsage();
                return ExitCodes.Success;

            default:
                Console.Error.WriteLine($"error: unknown command '{args[0]}'.");
                Console.Error.WriteLine();
                PrintUsage();
                return ExitCodes.Usage;
        }
    }

    private static async Task<int> InstallAsync(string packageId)
    {
        if (!IsValidPackageId(packageId))
        {
            Console.Error.WriteLine($"error: '{packageId}' is not a valid winget package id.");
            return ExitCodes.Usage;
        }

        Console.WriteLine($"Installing {packageId} ...");
        var winget = new WingetRunner();
        if (!await winget.InstallAsync(packageId))
        {
            return ExitCodes.Failure;
        }

        Console.WriteLine($"Installed {packageId}.");
        return ExitCodes.Success;
    }

    private static async Task<int> UpgradeAsync()
    {
        Console.WriteLine("Upgrading all winget packages ...");
        var winget = new WingetRunner();
        if (!await winget.UpgradeAllAsync())
        {
            return ExitCodes.Failure;
        }

        Console.WriteLine("Upgrade finished.");
        return ExitCodes.Success;
    }

    private static async Task<int> PackAsync(string path)
    {
        if (!File.Exists(path))
        {
            Console.Error.WriteLine($"error: pack file not found: {path}");
            return ExitCodes.EnvironmentError;
        }

        PackDefinition? pack;
        try
        {
            var json = await File.ReadAllTextAsync(path);
            pack = JsonSerializer.Deserialize<PackDefinition>(json, PackJsonOptions);
        }
        catch (JsonException ex)
        {
            Console.Error.WriteLine($"error: invalid pack file '{path}': {ex.Message}");
            return ExitCodes.Failure;
        }

        if (pack?.Packages is null || pack.Packages.Count == 0)
        {
            Console.Error.WriteLine($"error: pack file '{path}' does not define any packages.");
            return ExitCodes.Failure;
        }

        for (var index = 0; index < pack.Packages.Count; index++)
        {
            var packageId = pack.Packages[index]?.Trim() ?? string.Empty;
            if (!IsValidPackageId(packageId))
            {
                Console.Error.WriteLine(
                    $"error: package #{index + 1} in '{path}' is not a valid winget package id.");
                return ExitCodes.Failure;
            }

            pack.Packages[index] = packageId;
        }

        Console.WriteLine($"Installing {pack.Packages.Count} package(s) from '{path}'.");

        var winget = new WingetRunner();
        var results = new List<(string PackageId, bool Succeeded)>();
        for (var index = 0; index < pack.Packages.Count; index++)
        {
            var packageId = pack.Packages[index]!;
            Console.WriteLine();
            Console.WriteLine($"[{index + 1}/{pack.Packages.Count}] Installing {packageId}");

            var succeeded = await winget.InstallAsync(packageId);
            results.Add((packageId, succeeded));
            Console.WriteLine(succeeded ? "      ok" : "      failed");
        }

        var failures = results.Count(result => !result.Succeeded);
        Console.WriteLine();
        Console.WriteLine($"Pack '{path}': {results.Count - failures} succeeded, {failures} failed.");
        foreach (var (packageId, succeeded) in results)
        {
            Console.WriteLine($"  {(succeeded ? "ok  " : "fail")} {packageId}");
        }

        return failures == 0 ? ExitCodes.Success : ExitCodes.Failure;
    }

    private static async Task<int> UninstallAsync(string appName)
    {
        appName = appName.Trim();
        if (appName.Length == 0)
        {
            Console.Error.WriteLine("error: application name cannot be empty.");
            return ExitCodes.Usage;
        }

        var bcu = new BcuRunner();
        return await bcu.UninstallAsync(appName) ? ExitCodes.Success : ExitCodes.Failure;
    }

    private static bool IsValidPackageId(string packageId)
    {
        return packageId.Length > 0
            && !packageId.StartsWith('-')
            && !packageId.Any(char.IsWhiteSpace)
            && !packageId.Any(char.IsControl);
    }

    private static void PrintUsage()
    {
        Console.WriteLine(
            """
            mymanager - silent Windows software manager

            Usage:
              mymanager install <winget-id>     Silently install one package.
              mymanager upgrade                 Silently upgrade all packages.
              mymanager pack [json_path]        Install every winget id in a pack file (default: pack.json).
              mymanager uninstall <app_name>    Uninstall an installed application with BCU, including leftover cleanup.
              mymanager help                    Show this help.

            Exit codes:
              0  success
              1  invalid command line
              2  operation failed
              3  missing tool or file
            """);
    }

    private sealed class PackDefinition
    {
        public List<string?>? Packages { get; set; }
    }
}
