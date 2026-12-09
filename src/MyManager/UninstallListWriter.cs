using System.Xml.Linq;

namespace MyManager;

internal static class UninstallListWriter
{
    /// <summary>
    /// BCU-console only uninstalls from a .bcul uninstall list file, so the resolved display name
    /// is written as an exact-match filter using the XML shape BCUninstaller serializes.
    /// </summary>
    public static string Write(string displayName, string directory)
    {
        var path = Path.Combine(directory, $"mymanager-{Guid.NewGuid():N}.bcul");
        var document = new XDocument(
            new XDeclaration("1.0", "utf-8", null),
            new XElement("UninstallList",
                new XElement("Filters",
                    new XElement("Filter",
                        new XElement("Name", $"mymanager: {displayName}"),
                        new XElement("Exclude", "false"),
                        new XElement("ComparisonEntries",
                            new XElement("FilterCondition",
                                new XElement("InvertResults", "false"),
                                new XElement("ComparisonMethod", "Equals"),
                                new XElement("FilterText", displayName),
                                new XElement("TargetPropertyId", "DisplayName"),
                                new XElement("Enabled", "true"))),
                        new XElement("Enabled", "true"))),
                new XElement("Enabled", "true")));

        document.Save(path);
        return path;
    }
}
