using MyManager;

namespace MyManager.Tests;

public sealed class PackFileTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), $"mymanager-pack-{Guid.NewGuid():N}");

    public PackFileTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public async Task Loads_and_trims_package_ids()
    {
        var path = WritePack("""{ "packages": [ " Microsoft.PowerToys ", "7zip.7zip" ] }""");

        var pack = await PackFile.LoadAsync(path);

        Assert.Equal(new[] { "Microsoft.PowerToys", "7zip.7zip" }, pack.Packages);
    }

    [Fact]
    public async Task Missing_file_uses_the_environment_exit_code()
    {
        var ex = await Assert.ThrowsAsync<AppException>(
            () => PackFile.LoadAsync(Path.Combine(_directory, "missing.json")));

        Assert.Equal(ExitCodes.EnvironmentError, ex.ExitCode);
    }

    [Fact]
    public async Task Malformed_json_uses_the_failure_exit_code()
    {
        var path = WritePack("""{ "packages": 5 }""");

        var ex = await Assert.ThrowsAsync<AppException>(() => PackFile.LoadAsync(path));

        Assert.Equal(ExitCodes.Failure, ex.ExitCode);
        Assert.Contains("invalid pack file", ex.Message);
    }

    [Fact]
    public async Task Missing_package_list_is_rejected()
    {
        var path = WritePack("{}");

        var ex = await Assert.ThrowsAsync<AppException>(() => PackFile.LoadAsync(path));

        Assert.Equal(ExitCodes.Failure, ex.ExitCode);
        Assert.Contains("does not define any packages", ex.Message);
    }

    [Fact]
    public async Task Empty_package_list_is_rejected()
    {
        var path = WritePack("""{ "packages": [] }""");

        var ex = await Assert.ThrowsAsync<AppException>(() => PackFile.LoadAsync(path));

        Assert.Equal(ExitCodes.Failure, ex.ExitCode);
    }

    [Fact]
    public async Task Package_id_with_whitespace_is_rejected()
    {
        var path = WritePack("""{ "packages": [ "bad id" ] }""");

        var ex = await Assert.ThrowsAsync<AppException>(() => PackFile.LoadAsync(path));

        Assert.Equal(ExitCodes.Failure, ex.ExitCode);
        Assert.Contains("#1", ex.Message);
    }

    [Fact]
    public async Task Null_entry_is_rejected()
    {
        var path = WritePack("""{ "packages": [ null ] }""");

        var ex = await Assert.ThrowsAsync<AppException>(() => PackFile.LoadAsync(path));

        Assert.Equal(ExitCodes.Failure, ex.ExitCode);
    }

    private string WritePack(string contents)
    {
        var path = Path.Combine(_directory, "pack.json");
        File.WriteAllText(path, contents);
        return path;
    }
}
