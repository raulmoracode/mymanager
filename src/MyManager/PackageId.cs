namespace MyManager;

internal static class PackageId
{
    /// <summary>
    /// Rejects ids that are empty, look like a command-line switch, or contain whitespace or
    /// control characters. Those would either be meaningless to winget or change its arguments.
    /// </summary>
    public static bool IsValid(string packageId) =>
        packageId.Length > 0
        && !packageId.StartsWith('-')
        && !packageId.Any(char.IsWhiteSpace)
        && !packageId.Any(char.IsControl);
}
