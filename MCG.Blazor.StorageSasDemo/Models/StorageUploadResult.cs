namespace MCG.Blazor.StorageSasDemo.Models;

public sealed class StorageUploadResult
{
    public string ContainerName { get; init; } = string.Empty;

    public string BlobName { get; init; } = string.Empty;

    public Uri BlobUri { get; init; } = new("https://localhost");
}
