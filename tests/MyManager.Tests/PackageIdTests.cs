using MyManager;

namespace MyManager.Tests;

public sealed class PackageIdTests
{
    [Theory]
    [InlineData("Microsoft.PowerToys", true)]
    [InlineData("7zip.7zip", true)]
    [InlineData("Klocman.BulkCrapUninstaller", true)]
    [InlineData("", false)]
    [InlineData("-bad", false)]
    [InlineData("bad id", false)]
    [InlineData("bad\tid", false)]
    public void Validates_package_ids(string packageId, bool expected)
    {
        Assert.Equal(expected, PackageId.IsValid(packageId));
    }
}
