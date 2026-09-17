using Ontly.CSharp;
using Ontly.Domain;

namespace OntlyIndustrial.Fabric;

/// <summary>Loads and validates the Event Hub boundary contract from the external configuration tree.</summary>
public sealed class OntlyContractCatalog
{
    private readonly ContractDocument _contract;

    public OntlyContractCatalog(string configurationRoot)
    {
        ContractPath = Path.Combine(configurationRoot, "Contracts", "industrial.contract.yaml");
        var resolution = new ContractLoader().Load(ContractPath);
        if (!resolution.Success || resolution.Document is null)
            throw new InvalidDataException(FormatDiagnostics(resolution.Diagnostics));

        var compilation = new ContractCompiler().Compile(resolution.Document, new CSharpGenerator());
        if (!compilation.Success)
            throw new InvalidDataException(FormatDiagnostics(compilation.Diagnostics));

        _contract = resolution.Document;
    }

    public string ContractPath { get; }
    public string Context => _contract.Context;

    public void ValidatePayload(string typeName, object payload)
    {
        if (!_contract.Types.TryGetValue(typeName, out var type))
            throw new InvalidDataException($"Ontly type '{typeName}' is not defined in '{ContractPath}'.");

        var properties = payload.GetType().GetProperties()
            .ToDictionary(property => property.Name, property => property.GetValue(payload), StringComparer.OrdinalIgnoreCase);
        var missing = type.Attributes.Keys
            .Where(name => !properties.TryGetValue(name, out var value) || value is null)
            .ToArray();
        if (missing.Length > 0)
            throw new InvalidDataException($"Payload '{typeName}' violates the Ontly contract. Missing: {string.Join(", ", missing)}.");
    }

    private static string FormatDiagnostics(IEnumerable<ContractDiagnostic> diagnostics) =>
        string.Join(Environment.NewLine, diagnostics.Select(item => $"{item.Code}: {item.Message}"));
}
