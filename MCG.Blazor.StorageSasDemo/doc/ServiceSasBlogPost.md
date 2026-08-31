# Building a Blazor Service SAS demo with Microsoft Entra ID, Azure Blob Storage, and Bootstrap

## Introduction
When teams build secure document-sharing solutions on Azure, they often need a balance between strong internal authentication and simple external access. Internal users should sign in with Microsoft Entra ID, but external recipients may only need a time-limited link to download a file without signing in.

That requirement leads directly to Shared Access Signatures (SAS). However, not every SAS type supports every sharing pattern. In this sample, the goal is to upload a file, define a reusable container-level access policy, and generate a URL that can be centrally controlled through that policy. That is why this app uses a **Service SAS** rather than a **User Delegation SAS**.

This article walks through the complete scenario, the Blazor implementation approach, the Azure Storage configuration, and the architectural reasoning behind the SAS choice. It also compares **User Delegation SAS**, **Service SAS**, and **Account SAS** so you can choose the right option for your own solution.

## Scenario
A common business requirement is to let internal users sign in with Microsoft Entra ID, upload a document to Azure Blob Storage, configure a stored access policy on the container, and then generate a URL that can be shared with external recipients for time-limited read access.

That is the exact scenario implemented in `MCG.Blazor.StorageSasDemo`.

The app uses:
- Blazor Web App on .NET 10
- Bootstrap for the UI
- Microsoft Entra ID for user sign-in
- Azure Blob Storage for uploads
- A shared-key storage connection string to create stored access policies and Service SAS URLs

## Why this scenario uses Service SAS
This scenario depends on a **stored access policy** at the container level. A stored access policy is useful because it lets you:
- centralize the start time and expiry on the container
- issue SAS URLs that reference a policy identifier instead of embedding all limits directly in the token
- revoke or rotate access by changing or deleting the policy

That design works with **Service SAS**, but it does **not** work with **User Delegation SAS**.

## Why User Delegation SAS does not work here
A User Delegation SAS is signed with a user delegation key obtained through Microsoft Entra credentials. It is excellent when you want to avoid shared keys and authorize access based on Azure AD identities.

However, a User Delegation SAS has an important limitation for this scenario: **it does not support stored access policies**.

That means you cannot:
- create a container stored access policy
- generate a blob SAS that references that stored access policy identifier
- centrally revoke previously issued links by changing the stored access policy

Because this sample is specifically about creating a reusable, container-level policy and issuing shareable URLs from that policy, **Service SAS is the correct fit**.

## Service SAS vs User Delegation SAS vs Account SAS

### User Delegation SAS
Use User Delegation SAS when:
- your app authenticates to Azure Storage with Microsoft Entra ID
- you want to avoid shared keys
- you do not need stored access policies
- you want the SAS to be tied to a user delegation key lifecycle

Key characteristics:
- signed with a user delegation key
- preferred for blob and Data Lake workloads when possible
- does not support stored access policies
- strongest choice when you want Azure AD-based signing instead of account keys

### Service SAS
Use Service SAS when:
- you need a SAS for a specific blob, file, queue, or table resource
- you need to reference a stored access policy
- you are using a storage account shared key to sign the SAS

Key characteristics:
- signed with the storage account shared key
- can target a blob, container, file share item, queue, or table resource depending on the service
- supports stored access policies
- ideal for this sample because the SAS is generated from a named container policy

### Account SAS
Use Account SAS when:
- you need permissions at the storage account level
- you need access that spans service boundaries or service-level operations
- you need capabilities beyond a single blob or container

Key characteristics:
- signed with the storage account shared key
- can grant access across Blob, Queue, Table, and File services
- can authorize service-level and account-level operations
- broader and more powerful than Service SAS, so it should be used carefully

## Architecture of the sample
The sample is intentionally simple:
1. The user signs in with Microsoft Entra ID.
2. The Blazor page accepts a file upload.
3. The server uploads the blob to a selected container.
4. The user saves a read-only stored access policy on that container.
5. The app generates a Service SAS URL for the blob by using the policy identifier.

## Project setup

### 1. Configure Microsoft Entra ID
Update `appsettings.json` placeholders or environment settings for:
- `AzureAd:TenantId`
- `AzureAd:ClientId`
- `AzureAd:ClientSecret`
- `AzureAd:CallbackPath`
- `AzureAd:SignedOutCallbackPath`

For local development, use the same redirect URI pattern as the main app, for example:
- `https://localhost:{port}/signin-oidc`

### 2. Store the Azure Storage connection string securely
Do not commit the connection string to source control.

Use User Secrets from the `MCG.Blazor.StorageSasDemo` directory:

```powershell
dotnet user-secrets set "StorageDemo:ConnectionString" "<your-shared-key-connection-string>"
```

Optional settings:

```powershell
dotnet user-secrets set "StorageDemo:DefaultContainerName" "samples"
dotnet user-secrets set "StorageDemo:MaxUploadBytes" "104857600"
dotnet user-secrets set "StorageDemo:DefaultSasExpiryMinutes" "60"
```

You can also use environment variables:
- `StorageDemo__ConnectionString`
- `StorageDemo__DefaultContainerName`
- `StorageDemo__MaxUploadBytes`
- `StorageDemo__DefaultSasExpiryMinutes`

### 3. Run the app

```powershell
dotnet restore .\MCG.Blazor.StorageSasDemo\MCG.Blazor.StorageSasDemo.csproj
dotnet run --project .\MCG.Blazor.StorageSasDemo\MCG.Blazor.StorageSasDemo.csproj
```

### 4. Use the demo
1. Sign in with Microsoft Entra ID.
2. Enter or confirm the container name.
3. Select a file and upload it.
4. Create or update a stored access policy such as `download-policy`.
5. Generate the Service SAS URL.
6. Share the generated URL with the recipient.

## Important operational notes
- Stored access policy updates can take a short time to propagate.
- The sample uses read-only policy permissions to keep the sharing scenario focused and safer.
- Anyone who possesses the generated SAS URL can use it until it expires or the stored access policy is changed or removed.
- Because Service SAS uses a shared key, protect the storage account key carefully and rotate it according to your security policy.


## Final takeaway
If your goal is to let authenticated internal users create time-limited public-style download links that can later be revoked centrally through a container policy, **Service SAS with a stored access policy is the right design**.

If your goal is instead to avoid shared keys and issue ad hoc SAS tokens directly from Microsoft Entra-backed access, **User Delegation SAS is usually the better security model**—but not for the stored-access-policy scenario demonstrated here.

## Conclusion
This Blazor sample shows a practical pattern for combining modern enterprise authentication with controlled external file sharing. Microsoft Entra ID protects the application for internal users, Azure Blob Storage holds the content, and a container-level stored access policy makes it possible to issue Service SAS URLs that are both reusable and centrally manageable.

The most important design decision in this scenario is choosing the correct SAS type. Although User Delegation SAS is often the preferred security model for blob access because it avoids shared keys, it does not support stored access policies. For that reason, when your requirement is to create revocable, policy-based download links, Service SAS is the better fit.

In short, this approach is useful when you want a simple sharing experience for recipients, strong sign-in controls for publishers, and centralized control over link lifetime through Azure Storage policies. If those are your goals, this pattern provides a clean and effective foundation for a production-ready document-sharing solution.
