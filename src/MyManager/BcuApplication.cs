using System.Text.Json;

namespace MyManager;

/// <summary>An installed application as reported by <c>BCU-console list /F=json</c>.</summary>
internal sealed record BcuApplication(string DisplayName, string? Publisher, string? DisplayVersion);

internal static class BcuApplicationList
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    /// <summary>Parses BCU's JSON array, dropping entries without a display name.</summary>
    public static IReadOnlyList<BcuApplication> Parse(string json)
    {
        List<ApplicationDto>? applications;
        try
        {
            applications = JsonSerializer.Deserialize<List<ApplicationDto>>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            var trimmed = json.TrimStart();
            var versionHint = trimmed.StartsWith('[') || trimmed.StartsWith("null", StringComparison.Ordinal)
                ? string.Empty
                : " BCU 6.3 or later is required for JSON list output.";
            throw new AppException(
                $"the application list returned by BCU-console could not be read: {ex.Message}{versionHint}",
                ExitCodes.Failure);
        }

        if (applications is null)
        {
            return Array.Empty<BcuApplication>();
        }

        return applications
            .Where(application => !string.IsNullOrWhiteSpace(application.DisplayName))
            .Select(application => new BcuApplication(
                application.DisplayName!.Trim(),
                application.Publisher,
                application.DisplayVersion))
            .ToList();
    }

    private sealed class ApplicationDto
    {
        public string? DisplayName { get; set; }

        public string? DisplayVersion { get; set; }

        public string? Publisher { get; set; }
    }
}
