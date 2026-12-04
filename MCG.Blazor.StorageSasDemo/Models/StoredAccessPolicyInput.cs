using System.ComponentModel.DataAnnotations;

namespace MCG.Blazor.StorageSasDemo.Models;

public sealed class StoredAccessPolicyInput
{
    [Required]
    [RegularExpression("^(?=.{3,63}$)(?!.*--)[a-z0-9]+(-[a-z0-9]+)*$")]
    public string ContainerName { get; set; } = "samples";

    [Required]
    [RegularExpression("^[A-Za-z0-9-]{1,64}$")]
    public string PolicyName { get; set; } = "download-policy";

    [Required]
    public DateTimeOffset? StartsOnUtc { get; set; } = DateTimeOffset.UtcNow;

    [Required]
    public DateTimeOffset? ExpiresOnUtc { get; set; } = DateTimeOffset.UtcNow.AddHours(1);

    public bool AllowBlobPublicAccess { get; set; }
}
