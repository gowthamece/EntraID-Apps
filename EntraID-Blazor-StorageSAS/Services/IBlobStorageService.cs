using EntraID_Blazor_StorageSAS.Models;

namespace EntraID_Blazor_StorageSAS.Services
{
    public interface IBlobStorageService
    {
        Task<IEnumerable<BlobContainerInfo>> ListContainersAsync();
        Task<IEnumerable<BlobItemInfo>> ListBlobsAsync(string containerName);
        Task<SasResponse> GenerateUserDelegationSasAsync(string containerName, string? blobName, SasRequest request);
        Task<SasResponse> GenerateServiceSasAsync(string containerName, string? blobName, SasRequest request);
        Task<IEnumerable<AccessPolicyModel>> GetAccessPoliciesAsync(string containerName);
        Task SetAccessPoliciesAsync(string containerName, IEnumerable<AccessPolicyModel> policies);
    }
}
