using MyManager;

namespace MyManager.Tests;

public sealed class BcuLocatorTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), $"mymanager-bcu-{Guid.NewGuid():N}");

    public BcuLocatorTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Prefers_the_bundled_bcu_folder()
    {
        var bundledDirectory = Path.Combine(_directory, "BCU");
        Directory.CreateDirectory(bundledDirectory);
        var executable = Path.Combine(bundledDirectory, BcuLocator.ExecutableName);
        File.WriteAllText(executable, string.Empty);

        var located = BcuLocator.Locate(_directory);

        Assert.Equal(executable, located);
    }

    [Fact]
    public void Default_path_points_at_the_bcu_install_folder()
    {
        var expected = Path.Combine("BCUninstaller", BcuLocator.ExecutableName);

        Assert.EndsWith(expected, BcuLocator.DefaultExecutablePath());
    }
}
