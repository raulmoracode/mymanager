using MyManager;

namespace MyManager.Tests;

public sealed class WingetRunnerTests
{
    private const int PackageAlreadyInstalled = unchecked((int)0x8A150061);
    private const int UpdateNotApplicable = unchecked((int)0x8A15002B);

    [Fact]
    public async Task Install_returns_true_for_success()
    {
        var (runner, _) = Create(new ProcessResult(0, string.Empty, string.Empty));

        Assert.True(await runner.InstallAsync("Vendor.App"));
    }

    [Fact]
    public async Task Install_treats_already_installed_as_success()
    {
        var (runner, _) = Create(new ProcessResult(PackageAlreadyInstalled, string.Empty, string.Empty));

        Assert.True(await runner.InstallAsync("Vendor.App"));
    }

    [Fact]
    public async Task Install_returns_false_for_any_other_exit_code()
    {
        var (runner, _) = Create(new ProcessResult(unchecked((int)0x8A150014), string.Empty, string.Empty));

        Assert.False(await runner.InstallAsync("Vendor.App"));
    }

    [Fact]
    public async Task Install_passes_exact_silent_agreement_arguments()
    {
        var (runner, fake) = Create(new ProcessResult(0, string.Empty, string.Empty));

        await runner.InstallAsync("Vendor.App");

        var invocation = Assert.Single(fake.Invocations);
        Assert.Equal("winget", invocation.FileName);
        Assert.False(invocation.CaptureOutput);
        Assert.Equal(
            new[]
            {
                "install",
                "--id",
                "Vendor.App",
                "--exact",
                "--silent",
                "--accept-package-agreements",
                "--accept-source-agreements",
            },
            invocation.Arguments);
    }

    [Fact]
    public async Task Upgrade_treats_not_applicable_as_success()
    {
        var (runner, _) = Create(new ProcessResult(UpdateNotApplicable, string.Empty, string.Empty));

        Assert.True(await runner.UpgradeAllAsync());
    }

    [Fact]
    public async Task Upgrade_returns_false_on_failure()
    {
        var (runner, _) = Create(new ProcessResult(1, string.Empty, string.Empty));

        Assert.False(await runner.UpgradeAllAsync());
    }

    [Fact]
    public async Task Upgrade_passes_all_silent_agreement_arguments()
    {
        var (runner, fake) = Create(new ProcessResult(0, string.Empty, string.Empty));

        await runner.UpgradeAllAsync();

        Assert.Equal(
            new[]
            {
                "upgrade",
                "--all",
                "--silent",
                "--accept-package-agreements",
                "--accept-source-agreements",
            },
            Assert.Single(fake.Invocations).Arguments);
    }

    private static (WingetRunner Runner, FakeProcessRunner Fake) Create(ProcessResult result)
    {
        var fake = new FakeProcessRunner((_, _, _) => result);
        return (new WingetRunner(fake), fake);
    }
}
