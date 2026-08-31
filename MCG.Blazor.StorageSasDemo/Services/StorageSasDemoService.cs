using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using MCG.Blazor.StorageSasDemo.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Options;

namespace MCG.Blazor.StorageSasDemo.Services;

public sealed class StorageSasDemoService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly StorageSharedKeyCredential _sharedKeyCredential;
    private readonly StorageDemoOptions _options;
    private readonly ILogger<StorageSasDemoService> _logger;

    public StorageSasDemoService(IOptions<StorageDemoOptions> options, ILogger<StorageSasDemoService> logger)
    {
        _options = options.Value;
        _logger = logger;

        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("StorageDemo:ConnectionString is required. Configure it with User Secrets or an environment variable.");
        }

        var connectionValues = ParseConnectionString(_options.ConnectionString);
        if (!connectionValues.TryGetValue("AccountName", out var accountName) || string.IsNullOrWhiteSpace(accountName))
        {
            throw new InvalidOperationException("The storage connection string must include AccountName.");
        }

        if (!connectionValues.TryGetValue("AccountKey", out var accountKey) || string.IsNullOrWhiteSpace(accountKey))
        {
            throw new InvalidOperationException("The storage connection string must include AccountKey to create Service SAS URLs.");
        }

        _blobServiceClient = new BlobServiceClient(_options.ConnectionString);
        _sharedKeyCredential = new StorageSharedKeyCredential(accountName, accountKey);
    }

    public string DefaultContainerName => _options.DefaultContainerName;

    public long MaxUploadBytes => _options.MaxUploadBytes;

    public int DefaultSasExpiryMinutes => _options.DefaultSasExpiryMinutes;

    public async Task<StorageUploadResult> UploadFileAsync(string containerName, IBrowserFile file, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentNullException.ThrowIfNull(file);

        if (file.Size <= 0)
        {
            throw new InvalidOperationException("Select a file before uploading.");
        }

        if (file.Size > _options.MaxUploadBytes)
        {
            throw new InvalidOperationException($"The selected file exceeds the {_options.MaxUploadBytes:N0}-byte upload limit.");
        }

        var normalizedContainerName = containerName.Trim().ToLowerInvariant();
        var normalizedBlobName = NormalizeBlobName(file.Name);
        var containerClient = await GetReadyContainerAsync(normalizedContainerName, cancellationToken);
        var blobClient = containerClient.GetBlobClient(normalizedBlobName);

        await using var stream = file.OpenReadStream(_options.MaxUploadBytes, cancellationToken);
        await blobClient.UploadAsync(
            stream,
            new BlobUploadOptions
            {
                HttpHeaders = new BlobHttpHeaders
                {
                    ContentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType
                }
            },
            cancellationToken);

        _logger.LogInformation("Uploaded blob {BlobName} to container {ContainerName}.", normalizedBlobName, normalizedContainerName);

        return new StorageUploadResult
        {
            ContainerName = normalizedContainerName,
            BlobName = normalizedBlobName,
            BlobUri = blobClient.Uri
        };
    }

    public async Task SetStoredAccessPolicyAsync(StoredAccessPolicyInput input, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.StartsOnUtc is null || input.ExpiresOnUtc is null)
        {
            throw new InvalidOperationException("Start and expiry values are required.");
        }

        if (input.ExpiresOnUtc <= input.StartsOnUtc)
        {
            throw new InvalidOperationException("Expiry must be later than the start time.");
        }

        var normalizedContainerName = input.ContainerName.Trim().ToLowerInvariant();
        var normalizedPolicyName = input.PolicyName.Trim();
        var containerClient = await GetReadyContainerAsync(normalizedContainerName, cancellationToken);
        var currentPolicyResponse = await containerClient.GetAccessPolicyAsync(cancellationToken: cancellationToken);
        var signedIdentifiers = currentPolicyResponse.Value.SignedIdentifiers?.ToList() ?? [];

        signedIdentifiers.RemoveAll(identifier => string.Equals(identifier.Id, normalizedPolicyName, StringComparison.Ordinal));
        signedIdentifiers.Add(new BlobSignedIdentifier
        {
            Id = normalizedPolicyName,
            AccessPolicy = new BlobAccessPolicy
            {
                StartsOn = input.StartsOnUtc.Value.UtcDateTime,
                ExpiresOn = input.ExpiresOnUtc.Value.UtcDateTime,
                Permissions = "r"
            }
        });

        var publicAccessType = input.AllowBlobPublicAccess ? PublicAccessType.Blob : PublicAccessType.None;
        await containerClient.SetAccessPolicyAsync(publicAccessType, signedIdentifiers, cancellationToken: cancellationToken);

        _logger.LogInformation("Updated stored access policy {PolicyName} on container {ContainerName}.", normalizedPolicyName, normalizedContainerName);
    }

    public async Task<StorageSasResult> GenerateBlobReadSasUrlAsync(string containerName, string blobName, string policyName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(containerName);
        ArgumentException.ThrowIfNullOrWhiteSpace(blobName);
        ArgumentException.ThrowIfNullOrWhiteSpace(policyName);

        var normalizedContainerName = containerName.Trim().ToLowerInvariant();
        var normalizedBlobName = NormalizeBlobName(blobName);
        var normalizedPolicyName = policyName.Trim();

        var containerClient = _blobServiceClient.GetBlobContainerClient(normalizedContainerName);
        var blobClient = containerClient.GetBlobClient(normalizedBlobName);

        var existsResponse = await blobClient.ExistsAsync(cancellationToken);
        if (!existsResponse.Value)
        {
            throw new InvalidOperationException("The blob does not exist in the selected container.");
        }

        var accessPolicy = await containerClient.GetAccessPolicyAsync(cancellationToken: cancellationToken);
        var selectedPolicy = accessPolicy.Value.SignedIdentifiers?.FirstOrDefault(policy => string.Equals(policy.Id, normalizedPolicyName, StringComparison.Ordinal));

        if (selectedPolicy is null)
        {
            throw new InvalidOperationException("The selected stored access policy was not found on the container.");
        }

        if (selectedPolicy.AccessPolicy?.ExpiresOn is not DateTimeOffset expiresOn)
        {
            throw new InvalidOperationException("The stored access policy must define an expiry time.");
        }

        var sasBuilder = new BlobSasBuilder
        {
            BlobContainerName = normalizedContainerName,
            BlobName = normalizedBlobName,
            Resource = "b",
            Identifier = normalizedPolicyName,
            Protocol = SasProtocol.Https
        };

        var sasQuery = sasBuilder.ToSasQueryParameters(_sharedKeyCredential).ToString();
        var sasUrl = new UriBuilder(blobClient.Uri)
        {
            Query = sasQuery
        }.Uri;

        _logger.LogInformation("Generated Service SAS for blob {BlobName} in container {ContainerName} using policy {PolicyName}.", normalizedBlobName, normalizedContainerName, normalizedPolicyName);

        return new StorageSasResult
        {
            ContainerName = normalizedContainerName,
            BlobName = normalizedBlobName,
            Url = sasUrl.AbsoluteUri,
            ExpiresOnUtc = expiresOn
        };
    }

    private async Task<BlobContainerClient> GetReadyContainerAsync(string containerName, CancellationToken cancellationToken)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

        if (_options.CreateContainerIfMissing)
        {
            await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        }

        return containerClient;
    }

    private static string NormalizeBlobName(string blobName)
    {
        var normalized = Path.GetFileName(blobName)?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new InvalidOperationException("A valid blob name is required.");
        }

        return normalized;
    }

    private static Dictionary<string, string> ParseConnectionString(string connectionString)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var segment in connectionString.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var separatorIndex = segment.IndexOf('=');
            if (separatorIndex <= 0 || separatorIndex == segment.Length - 1)
            {
                continue;
            }

            var key = segment[..separatorIndex];
            var value = segment[(separatorIndex + 1)..];
            values[key] = value;
        }

        return values;
    }
}
