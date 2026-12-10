using MyManager;

namespace MyManager.Tests;

public sealed class BcuRunnerTests
{
    [Fact]
    public async Task Missing_bcu_uses_the_environment_exit_code()
    {
        var processRunner = new FakeProcessRunner(
            (_, _, _) => new ProcessResult(ExitCodes.Success, string.Empty, string.Empty));
        var bcu = new BcuRunner(
            processRunner,
            new WingetRunner(processRunner),
            Path.GetTempPath(),
            locate: _ => null,
            isInteractive: () => false);

        var exception = await Assert.ThrowsAsync<AppException>(
            () => bcu.UninstallAsync("Notepad++"));

        Assert.Equal(ExitCodes.EnvironmentError, exception.ExitCode);
    }
}
