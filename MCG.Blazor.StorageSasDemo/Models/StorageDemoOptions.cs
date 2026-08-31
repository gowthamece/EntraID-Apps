using System.ComponentModel.DataAnnotations;

namespace MCG.Blazor.StorageSasDemo.Models;

public sealed class StorageDemoOptions
{
    public const string SectionName = "StorageDemo";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Required]
    [RegularExpression("^(?=.{3,63}$)(?!.*--)[a-z0-9]+(-[a-z0-9]+)*$")]
    public string DefaultContainerName { get; init; } = "samples";

    [Range(1, 2147483647)]
    public long MaxUploadBytes { get; init; } = 104_857_600;

    [Range(1, 1440)]
    public int DefaultSasExpiryMinutes { get; init; } = 60;

    public bool CreateContainerIfMissing { get; init; } = true;
}
