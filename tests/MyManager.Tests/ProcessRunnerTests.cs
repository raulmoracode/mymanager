using MyManager;

namespace MyManager.Tests;

public sealed class ProcessRunnerTests
{
    [Fact]
    public async Task Kills_a_process_that_exceeds_the_timeout()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var runner = new ProcessRunner();

        var exception = await Assert.ThrowsAsync<AppException>(() =>
            runner.RunAsync(
                "cmd.exe",
                new[] { "/c", "ping -n 11 127.0.0.1 >nul" },
                captureOutput: false,
                TimeSpan.FromMilliseconds(200)));

        Assert.Equal(ExitCodes.Failure, exception.ExitCode);
    }
}
