# EntraID-Blazor-StorageSAS

This Blazor Server (.NET 10) app demonstrates listing blob containers, generating SAS URLs (user delegation and service SAS), and managing stored access policies.

## Setup

1. Register an Azure AD app with redirect URI `https://localhost:{port}/signin-oidc` and set ClientId and TenantId in `appsettings.json`.
2. Add storage account name and add the account key to user secrets:

```powershell
cd EntraID-Blazor-StorageSAS
dotnet user-secrets init
dotnet user-secrets set "AzureStorage:AccountKey" "<your-account-key>"
```

3. Run the app:

```
dotnet run --project EntraID-Blazor-StorageSAS
```

4. Sign-in and navigate to /containers to list containers.

## Notes
- User delegation SAS requires the signed-in identity to have the appropriate RBAC (Storage Blob Delegator or Storage Blob Data Contributor) or elevated permissions.
- Service SAS generation requires the storage account key; do not commit secrets.

