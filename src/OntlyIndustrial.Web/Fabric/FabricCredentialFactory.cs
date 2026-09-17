using Azure.Core;
using Azure.Identity;

namespace OntlyIndustrial.Fabric;

public static class FabricCredentialFactory
{
    public static TokenCredential Create(FabricOptions options) => Create(
        options.CredentialMode,
        options.ManagedIdentityClientId,
        options.AzureTenantId,
        options.AzureClientId,
        options.AzureClientSecret,
        "Fabric");

    public static TokenCredential CreateFabric(FabricOptions options)
    {
        var hasDedicatedSettings = options.FabricCredentialMode is not null ||
            !string.IsNullOrWhiteSpace(options.FabricManagedIdentityClientId) ||
            !string.IsNullOrWhiteSpace(options.FabricTenantId) ||
            !string.IsNullOrWhiteSpace(options.FabricClientId) ||
            !string.IsNullOrWhiteSpace(options.FabricClientSecret);

        return hasDedicatedSettings
            ? Create(
                options.FabricCredentialMode ?? FabricCredentialMode.ServicePrincipal,
                options.FabricManagedIdentityClientId,
                options.FabricTenantId,
                options.FabricClientId,
                options.FabricClientSecret,
                "Fabric")
            : Create(options);
    }

    private static TokenCredential Create(
        FabricCredentialMode mode,
        string managedIdentityClientId,
        string tenantId,
        string clientId,
        string clientSecret,
        string settingPrefix) => mode switch
    {
        FabricCredentialMode.ManagedIdentity => string.IsNullOrWhiteSpace(managedIdentityClientId)
            ? new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned)
            : new ManagedIdentityCredential(
                ManagedIdentityId.FromUserAssignedClientId(managedIdentityClientId)),
        FabricCredentialMode.ServicePrincipal => CreateServicePrincipalCredential(
            tenantId,
            clientId,
            clientSecret,
            settingPrefix),
        _ => new DefaultAzureCredential()
    };

    private static ClientSecretCredential CreateServicePrincipalCredential(
        string tenantId,
        string clientId,
        string clientSecret,
        string settingPrefix)
    {
        if (string.IsNullOrWhiteSpace(tenantId) ||
            string.IsNullOrWhiteSpace(clientId) ||
            string.IsNullOrWhiteSpace(clientSecret))
            throw new InvalidOperationException(
                $"{settingPrefix}CredentialMode=ServicePrincipal richiede TenantId, ClientId e ClientSecret dedicati.");

        return new ClientSecretCredential(
            tenantId,
            clientId,
            clientSecret);
    }
}
