using System.Text.Json;

namespace MyManager;

/// <summary>The winget ids listed in a pack file, trimmed and validated.</summary>
internal sealed class PackFile
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    private PackFile(IReadOnlyList<string> packages)
    {
        Packages = packages;
    }

    public IReadOnlyList<string> Packages { get; }

    /// <summary>Reads and validates a pack file, or throws <see cref="AppException"/> with the exit code to use.</summary>
    public static async Task<PackFile> LoadAsync(string path)
    {
        if (!File.Exists(path))
        {
            throw new AppException($"pack file not found: {path}", ExitCodes.EnvironmentError);
        }

        Definition? definition;
        try
        {
            var json = await File.ReadAllTextAsync(path);
            definition = JsonSerializer.Deserialize<Definition>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new AppException($"invalid pack file '{path}': {ex.Message}", ExitCodes.Failure);
        }

        if (definition?.Packages is null || definition.Packages.Count == 0)
        {
            throw new AppException($"pack file '{path}' does not define any packages.", ExitCodes.Failure);
        }

        var packages = new List<string>(definition.Packages.Count);
        for (var index = 0; index < definition.Packages.Count; index++)
        {
            var packageId = definition.Packages[index]?.Trim() ?? string.Empty;
            if (!PackageId.IsValid(packageId))
            {
                throw new AppException(
                    $"package #{index + 1} in '{path}' is not a valid winget package id.",
                    ExitCodes.Failure);
            }

            packages.Add(packageId);
        }

        return new PackFile(packages);
    }

    private sealed class Definition
    {
        public List<string?>? Packages { get; set; }
    }
}
