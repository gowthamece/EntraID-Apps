namespace EntraID_Blazor_StorageSAS.Models
{
    public class BlobContainerInfo
    {
        public string Name { get; set; } = string.Empty;
        public DateTime? LastModified { get; set; }
    }

    public class BlobItemInfo
    {
        public string Name { get; set; } = string.Empty;
        public long ContentLength { get; set; }
        public DateTime? LastModified { get; set; }
    }

    public class SasRequest
    {
        public Azure.Storage.Sas.BlobSasPermissions Permissions { get; set; } = Azure.Storage.Sas.BlobSasPermissions.Read;
        public DateTimeOffset? StartsOn { get; set; }
        public DateTimeOffset? ExpiresOn { get; set; }
    }

    public class SasResponse
    {
        public string SasUrl { get; set; } = string.Empty;
    }

    public class AccessPolicyModel
    {
        public string Id { get; set; } = string.Empty;
        public DateTimeOffset? StartsOn { get; set; }
        public DateTimeOffset? ExpiresOn { get; set; }
        public string Permissions { get; set; } = string.Empty;
    }
}
