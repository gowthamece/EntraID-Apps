namespace MCG.Blazor.StorageSasDemo.Models;

public sealed class StorageSasResult
{
    public string BlobName { get; init; } = string.Empty;

    public string ContainerName { get; init; } = string.Empty;

    public string Url { get; init; } = string.Empty;

    public DateTimeOffset? ExpiresOnUtc { get; init; }
}
