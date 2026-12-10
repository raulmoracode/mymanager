namespace MyManager;

internal static class AppNameMatcher
{
    /// <summary>
    /// Returns exact display-name matches when there are any. Otherwise, when substring matching is
    /// allowed, returns case-insensitive substring matches; without it an empty list is returned.
    /// </summary>
    public static IReadOnlyList<BcuApplication> Find(
        IReadOnlyList<BcuApplication> installed,
        string appName,
        bool allowSubstring)
    {
        var exactMatches = installed
            .Where(application => string.Equals(application.DisplayName, appName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (exactMatches.Count > 0 || !allowSubstring)
        {
            return exactMatches;
        }

        return installed
            .Where(application => application.DisplayName.Contains(appName, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
