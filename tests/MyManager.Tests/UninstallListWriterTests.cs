using System.Xml.Linq;
using MyManager;

namespace MyManager.Tests;

public sealed class UninstallListWriterTests : IDisposable
{
    private readonly string _directory =
        Path.Combine(Path.GetTempPath(), $"mymanager-bcul-{Guid.NewGuid():N}");

    public UninstallListWriterTests()
    {
        Directory.CreateDirectory(_directory);
    }

    public void Dispose()
    {
        Directory.Delete(_directory, recursive: true);
    }

    [Fact]
    public void Writes_an_exact_display_name_filter()
    {
        var path = UninstallListWriter.Write("Notepad++", _directory);

        Assert.StartsWith(_directory, path);
        Assert.True(File.Exists(path));

        var document = XDocument.Load(path);
        Assert.Equal("UninstallList", document.Root!.Name.LocalName);

        var condition = document.Root
            .Element("Filters")!
            .Element("Filter")!
            .Element("ComparisonEntries")!
            .Element("FilterCondition")!;

        Assert.Equal("Equals", condition.Element("ComparisonMethod")!.Value);
        Assert.Equal("DisplayName", condition.Element("TargetPropertyId")!.Value);
        Assert.Equal("Notepad++", condition.Element("FilterText")!.Value);
    }

    [Fact]
    public void Each_write_uses_a_unique_file_name()
    {
        var first = UninstallListWriter.Write("App", _directory);
        var second = UninstallListWriter.Write("App", _directory);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Xml_special_characters_are_escaped()
    {
        var path = UninstallListWriter.Write("Tools & <Utilities>", _directory);

        var condition = XDocument.Load(path).Root!
            .Element("Filters")!
            .Element("Filter")!
            .Element("ComparisonEntries")!
            .Element("FilterCondition")!;

        Assert.Equal("Tools & <Utilities>", condition.Element("FilterText")!.Value);
    }
}
