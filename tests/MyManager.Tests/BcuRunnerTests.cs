using System.Text.Json;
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

    [Fact]
    public async Task Ambiguous_name_without_interactive_input_fails()
    {
        var fake = new FakeProcessRunner((_, _, _) =>
            new ProcessResult(ExitCodes.Success, ListJson("Stub App", "Stub App Helper"), string.Empty));

        Assert.False(await Create(fake).UninstallAsync("Stub", allowSubstring: true));
        Assert.Single(fake.Invocations);
        Assert.True(fake.Invocations[0].CaptureOutput);
    }

    [Fact]
    public async Task Exact_match_is_required_without_allow_substring()
    {
        var fake = new FakeProcessRunner((_, _, _) =>
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty));

        Assert.False(await Create(fake).UninstallAsync("Stub"));
        Assert.Single(fake.Invocations);
    }

    [Fact]
    public async Task Substring_match_is_used_when_allow_substring_is_set()
    {
        var responses = new Queue<ProcessResult>(new[]
        {
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty),
            new ProcessResult(ExitCodes.Success, string.Empty, string.Empty),
            new ProcessResult(ExitCodes.Success, ListJson(), string.Empty),
        });
        var fake = new FakeProcessRunner((_, _, _) => responses.Dequeue());

        Assert.True(await Create(fake).UninstallAsync("Stub", allowSubstring: true));
        Assert.Equal(3, fake.Invocations.Count);
    }

    [Fact]
    public async Task Dry_run_uses_the_bcu_preview_and_skips_verification()
    {
        var responses = new Queue<ProcessResult>(new[]
        {
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty),
            new ProcessResult(ExitCodes.Success, string.Empty, string.Empty),
        });
        var fake = new FakeProcessRunner((_, _, _) => responses.Dequeue());

        Assert.True(await Create(fake).UninstallAsync("Stub App", dryRun: true));
        Assert.Equal(2, fake.Invocations.Count);
        Assert.Contains("/N", fake.Invocations[^1].Arguments);
    }

    [Fact]
    public async Task Dry_run_that_matches_nothing_returns_false()
    {
        var responses = new Queue<ProcessResult>(new[]
        {
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty),
            new ProcessResult(1, string.Empty, string.Empty),
        });
        var fake = new FakeProcessRunner((_, _, _) => responses.Dequeue());

        Assert.False(await Create(fake).UninstallAsync("Stub App", dryRun: true));
        Assert.Equal(2, fake.Invocations.Count);
    }

    [Fact]
    public async Task Cancelled_uninstall_returns_false()
    {
        var fake = new FakeProcessRunner((_, arguments, _) => arguments[0] == "list"
            ? new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty)
            : new ProcessResult(1223, string.Empty, string.Empty));

        Assert.False(await Create(fake).UninstallAsync("Stub App"));
        Assert.Equal("uninstall", fake.Invocations[^1].Arguments[0]);
    }

    [Fact]
    public async Task Success_is_reported_only_after_the_application_is_gone()
    {
        var responses = new Queue<ProcessResult>(new[]
        {
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty),
            new ProcessResult(ExitCodes.Success, string.Empty, string.Empty),
            new ProcessResult(ExitCodes.Success, ListJson(), string.Empty),
        });
        var fake = new FakeProcessRunner((_, _, _) => responses.Dequeue());

        Assert.True(await Create(fake).UninstallAsync("Stub App"));
        Assert.Equal(3, fake.Invocations.Count);
    }

    [Fact]
    public async Task Success_reports_failure_when_the_application_is_still_listed()
    {
        var responses = new Queue<ProcessResult>(new[]
        {
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty),
            new ProcessResult(ExitCodes.Success, string.Empty, string.Empty),
            new ProcessResult(ExitCodes.Success, ListJson("Stub App"), string.Empty),
        });
        var fake = new FakeProcessRunner((_, _, _) => responses.Dequeue());

        Assert.False(await Create(fake).UninstallAsync("Stub App"));
        Assert.Equal(3, fake.Invocations.Count);
    }

    [Fact]
    public void Describe_escapes_markup()
    {
        var text = BcuRunner.Describe(new BcuApplication("App [x86]", "Pub [ltd]", "1.0"));

        Assert.Equal("App [[x86]] (Pub [[ltd]], version 1.0)", text);
    }

    private static BcuRunner Create(FakeProcessRunner fake) =>
        new(
            fake,
            new WingetRunner(fake),
            Path.GetTempPath(),
            locate: _ => "BCU-console.exe",
            isInteractive: () => false);

    private static string ListJson(params string[] displayNames) =>
        JsonSerializer.Serialize(displayNames.Select(name => new { DisplayName = name }));
}
