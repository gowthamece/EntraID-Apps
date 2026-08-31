using Azure;
using Azure.Core;
using Azure.Identity;
using Azure.Storage;
using Azure.Storage.Blobs;
using Azure.Storage.Sas;
using EntraID_Blazor_StorageSAS.Models;

namespace EntraID_Blazor_StorageSAS.Services
{
    public class BlobStorageService : IBlobStorageService
    {
        private readonly ILogger<BlobStorageService> _logger;
        private readonly IConfiguration _config;
        private readonly TokenCredential _credential;

        public BlobStorageService(ILogger<BlobStorageService> logger, IConfiguration config, TokenCredential credential)
        {
            _logger = logger;
            _config = config;
            _credential = credential;
        }

        private string AccountName => _config["AzureStorage:AccountName"] ?? string.Empty;

        public async Task<IEnumerable<Models.BlobContainerInfo>> ListContainersAsync()
        {
            var serviceUri = new Uri($"https://{AccountName}.blob.core.windows.net");
            var client = new BlobServiceClient(serviceUri, _credential);

            var list = new List<Models.BlobContainerInfo>();
            await foreach (var item in client.GetBlobContainersAsync())
            {
                list.Add(new Models.BlobContainerInfo
                {
                    Name = item.Name,
                    LastModified = item.Properties.LastModified.UtcDateTime
                });
            }
            return list;
        }

        public async Task<IEnumerable<BlobItemInfo>> ListBlobsAsync(string containerName)
        {
            var serviceUri = new Uri($"https://{AccountName}.blob.core.windows.net");
            var client = new BlobServiceClient(serviceUri, _credential);
            var container = client.GetBlobContainerClient(containerName);

            var list = new List<BlobItemInfo>();
            await foreach (var blob in container.GetBlobsAsync())
            {
                list.Add(new BlobItemInfo { Name = blob.Name, ContentLength = blob.Properties.ContentLength ?? 0, LastModified = blob.Properties.LastModified?.UtcDateTime });
            }
            return list;
        }

        public async Task<SasResponse> GenerateUserDelegationSasAsync(string containerName, string? blobName, SasRequest request)
        {
            var serviceUri = new Uri($"https://{AccountName}.blob.core.windows.net");
            var client = new BlobServiceClient(serviceUri, _credential);

            DateTimeOffset startsOn = request.StartsOn ?? DateTimeOffset.UtcNow.AddMinutes(-5);
            DateTimeOffset expiresOn = request.ExpiresOn ?? DateTimeOffset.UtcNow.AddHours(1);

            var key = await client.GetUserDelegationKeyAsync(startsOn, expiresOn);

            var sasBuilder = new BlobSasBuilder
            {
                StartsOn = startsOn,
                ExpiresOn = expiresOn,
                BlobContainerName = containerName
            };

            if (!string.IsNullOrEmpty(blobName))
            {
                sasBuilder.BlobName = blobName;
                sasBuilder.Resource = "b"; // blob
            }
            else
            {
                sasBuilder.Resource = "c"; // container
            }

            sasBuilder.SetPermissions(request.Permissions);

            var sas = sasBuilder.ToSasQueryParameters(key, AccountName).ToString();

            var baseUrl = string.IsNullOrEmpty(blobName)
                ? $"https://{AccountName}.blob.core.windows.net/{containerName}"
                : $"https://{AccountName}.blob.core.windows.net/{containerName}/{blobName}";

            return new SasResponse { SasUrl = baseUrl + "?" + sas };
        }

        public Task<SasResponse> GenerateServiceSasAsync(string containerName, string? blobName, SasRequest request)
        {
            var accountKey = _config["AzureStorage:AccountKey"];
            if (string.IsNullOrEmpty(accountKey))
            {
                throw new InvalidOperationException("Storage account key is not configured.");
            }

            var sharedKey = new StorageSharedKeyCredential(AccountName, accountKey);
            var sasBuilder = new BlobSasBuilder
            {
                StartsOn = request.StartsOn ?? DateTimeOffset.UtcNow.AddMinutes(-5),
                ExpiresOn = request.ExpiresOn ?? DateTimeOffset.UtcNow.AddHours(1),
                BlobContainerName = containerName
            };

            if (!string.IsNullOrEmpty(blobName))
            {
                sasBuilder.BlobName = blobName;
                sasBuilder.Resource = "b";
            }
            else
            {
                sasBuilder.Resource = "c";
            }

            sasBuilder.SetPermissions(request.Permissions);

            var sas = sasBuilder.ToSasQueryParameters(sharedKey).ToString();
            var baseUrl = string.IsNullOrEmpty(blobName)
                ? $"https://{AccountName}.blob.core.windows.net/{containerName}"
                : $"https://{AccountName}.blob.core.windows.net/{containerName}/{blobName}";

            return Task.FromResult(new SasResponse { SasUrl = baseUrl + "?" + sas });
        }

        public async Task<IEnumerable<AccessPolicyModel>> GetAccessPoliciesAsync(string containerName)
        {
            var accountKey = _config["AzureStorage:AccountKey"];
            if (string.IsNullOrEmpty(accountKey))
            {
                throw new InvalidOperationException("Storage account key is not configured.");
            }

            var sharedKey = new StorageSharedKeyCredential(AccountName, accountKey);
            var container = new BlobContainerClient(new Uri($"https://{AccountName}.blob.core.windows.net/{containerName}"), sharedKey);

            var result = await container.GetAccessPolicyAsync();
            var list = new List<AccessPolicyModel>();
            foreach (var id in result.Value.SignedIdentifiers)
            {
                list.Add(new AccessPolicyModel
                {
                    Id = id.Id,
                    StartsOn = id.AccessPolicy.StartsOn,
                    ExpiresOn = id.AccessPolicy.ExpiresOn,
                    Permissions = id.AccessPolicy.Permissions
                });
            }
            return list;
        }

        public async Task SetAccessPoliciesAsync(string containerName, IEnumerable<AccessPolicyModel> policies)
        {
            var accountKey = _config["AzureStorage:AccountKey"];
            if (string.IsNullOrEmpty(accountKey))
            {
                throw new InvalidOperationException("Storage account key is not configured.");
            }

            var sharedKey = new StorageSharedKeyCredential(AccountName, accountKey);
            var container = new BlobContainerClient(new Uri($"https://{AccountName}.blob.core.windows.net/{containerName}"), sharedKey);

            var identifiers = policies.Select(p => new Azure.Storage.Blobs.Models.BlobSignedIdentifier
            {
                Id = p.Id,
                AccessPolicy = new Azure.Storage.Blobs.Models.BlobAccessPolicy
                {
                    StartsOn = p.StartsOn ?? DateTimeOffset.UtcNow.AddMinutes(-5),
                    ExpiresOn = p.ExpiresOn ?? DateTimeOffset.UtcNow.AddHours(1),
                    Permissions = p.Permissions
                }
            }).ToList();

            await container.SetAccessPolicyAsync(Azure.Storage.Blobs.Models.PublicAccessType.None, identifiers);
        }
    }
}
