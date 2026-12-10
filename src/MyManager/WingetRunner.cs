namespace MyManager;

internal sealed class WingetRunner
{
    // Package already installed; winget refuses the install but the requested state is reached.
    private const int PackageAlreadyInstalled = unchecked((int)0x8A150061);

    // No applicable update found; `upgrade --all` reports it when everything is current.
    private const int UpdateNotApplicable = unchecked((int)0x8A15002B);

    private static readonly string[] AgreementFlags =
    {
        "--accept-package-agreements",
        "--accept-source-agreements",
    };

    private static readonly TimeSpan OperationTimeout = TimeSpan.FromMinutes(30);

    private readonly IProcessRunner _processRunner;

    public WingetRunner(IProcessRunner processRunner)
    {
        _processRunner = processRunner;
    }

    /// <summary>Installs one package silently and returns false when winget reports a failure.</summary>
    public async Task<bool> InstallAsync(string packageId)
    {
        var arguments = new List<string> { "install", "--id", packageId, "--exact", "--silent" };
        arguments.AddRange(AgreementFlags);

        var result = await _processRunner.RunAsync("winget", arguments, captureOutput: false, OperationTimeout);
        if (result.ExitCode == PackageAlreadyInstalled)
        {
            Ui.Note($"{packageId} is already installed.");
            return true;
        }

        return CheckExitCode(result, $"install {packageId}");
    }

    /// <summary>Upgrades every package with an available update and returns false on failure.</summary>
    public async Task<bool> UpgradeAllAsync()
    {
        var arguments = new List<string> { "upgrade", "--all", "--silent" };
        arguments.AddRange(AgreementFlags);

        var result = await _processRunner.RunAsync("winget", arguments, captureOutput: false, OperationTimeout);
        if (result.ExitCode == UpdateNotApplicable)
        {
            Ui.Note("no applicable upgrades were found.");
            return true;
        }

        return CheckExitCode(result, "upgrade --all");
    }

    private static bool CheckExitCode(ProcessResult result, string description)
    {
        if (result.ExitCode == ExitCodes.Success)
        {
            return true;
        }

        Ui.Error($"winget {description} failed with exit code 0x{result.ExitCode:X8} ({result.ExitCode}).");
        return false;
    }
}
