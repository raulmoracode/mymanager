namespace MyManager;

internal static class AppNameMatcher
{
    /// <summary>
    /// Returns exact display-name matches when there are any, otherwise case-insensitive
    /// substring matches. An empty result means nothing matched.
    /// </summary>
    public static IReadOnlyList<BcuApplication> Find(IReadOnlyList<BcuApplication> installed, string appName)
    {
        var exactMatches = installed
            .Where(application => string.Equals(application.DisplayName, appName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (exactMatches.Count > 0)
        {
            return exactMatches;
        }

        return installed
            .Where(application => application.DisplayName.Contains(appName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
