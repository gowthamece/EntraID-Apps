using Azure.Core;
using Azure.Identity;
using EntraID_Blazor_StorageSAS;
using EntraID_Blazor_StorageSAS.Services;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;

var builder = WebApplication.CreateBuilder(args);

// Add services
var azureAd = builder.Configuration.GetSection("AzureAd");

builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(azureAd)
    .EnableTokenAcquisitionToCallDownstreamApi()
    .AddInMemoryTokenCaches();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddControllersWithViews()
    .AddMicrosoftIdentityUI();

builder.Services.AddRazorPages();

// Register DefaultAzureCredential for delegated calls (developer identity)
builder.Services.AddSingleton<TokenCredential>(sp =>
{
    var options = new DefaultAzureCredentialOptions
    {
        ExcludeEnvironmentCredential = false,
        ExcludeManagedIdentityCredential = true,
        ExcludeVisualStudioCredential = false,
        ExcludeVisualStudioCodeCredential = true,
        ExcludeAzureCliCredential = false,
        ExcludeInteractiveBrowserCredential = false,
        TenantId = builder.Configuration["AzureAd:TenantId"]
    };
    return new DefaultAzureCredential(options);
});

// Register Blob storage service
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();

app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .RequireAuthorization();

app.MapControllers();

app.MapRazorPages();

app.Run();
