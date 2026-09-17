namespace OntlyIndustrial.Fabric;

public enum FabricCredentialMode
{
    Default,
    ManagedIdentity,
    ServicePrincipal
}

public sealed class FabricOptions
{
    public const string SectionName = "Fabric";
    public string EventHubsConnectionString { get; set; } = string.Empty;
    public string EventHubName { get; set; } = string.Empty;
    public string FabricQueryUri { get; set; } = string.Empty;
    public string FabricDatabase { get; set; } = string.Empty;
    public FabricCredentialMode? FabricCredentialMode { get; set; }
    public string FabricManagedIdentityClientId { get; set; } = string.Empty;
    public string FabricTenantId { get; set; } = string.Empty;
    public string FabricClientId { get; set; } = string.Empty;
    public string FabricClientSecret { get; set; } = string.Empty;
    public string SchemaRegistryGroup { get; set; } = "OntlyIndustrial";
    public string SchemaRegistryName { get; set; } = "OntlyIndustrialEvent";
    public string SchemaRegistryEndpoint { get; set; } = string.Empty;
    public bool IncludeNullFields { get; set; } = true;
    public FabricCredentialMode CredentialMode { get; set; } =
        global::OntlyIndustrial.Fabric.FabricCredentialMode.Default;
    public string ManagedIdentityClientId { get; set; } = string.Empty;
    public string AzureTenantId { get; set; } = string.Empty;
    public string AzureClientId { get; set; } = string.Empty;
    public string AzureClientSecret { get; set; } = string.Empty;
}
