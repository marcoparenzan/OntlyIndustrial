# External configuration

## Repository template

The repository contains a sanitized mirror at [`ops/config`](ops/config/README.md).
It preserves the external configuration structure and runnable demo definitions,
but replaces every environment-specific connection value and credential with a
placeholder. Copy it outside the repository before populating it; do not use the
template as a secret store.

The binary HMI spritesheet is not duplicated in the template. Add the approved
asset to the copied configuration root as described by the template README.

## Root folder

The Web application reads `OntlyIndustrial:ConfigurationRoot` from
`src/OntlyIndustrial.Web/appsettings.json`. The current value is:

```text
$(configFolder)
```

The external root contains everything that varies across demos, plants, and environments:

```text
$(configFolder)\
  appsettings.json                    # Fabric connection and options
  Scenarios\conveyor-line\
    simulator.yaml                    # simulation domain and parameters
    behavior.py                       # dynamic PySharp behavior
  Questions\questions.py             # supported question catalog
  Chat\system-prompt.md               # Ralf policy
  Contracts\
    ontly.yaml                        # Ontly project
    industrial.contract.yaml          # entities and Event Hub messages
  Hmi\conveyor-line\
    layout.yaml                       # scenes, visuals, boundaries, and movements
    layout.csx                        # snapshot-to-layout mapping
    assets\images\                    # spritesheet and scene images
```

## Loading process

1. During compilation, `Ontly.Generators` reads the sanitized contract in
   `ops/config/Contracts/industrial.contract.yaml` as an MSBuild
   `AdditionalFiles` input and generates the core domain records and scalars.
2. ASP.NET reads the local configuration and resolves the external root.
3. The Web application adds `$(configFolder)\appsettings.json` to the application configuration.
4. Environment variables are loaded again so deployed secrets can override external JSON values.
5. `ScenarioCatalog` deserializes every `simulator.yaml` and `layout.yaml` file.
6. PySharp runs definition scripts without CPython. The layout currently remains a C# script.
7. Ontly loads the active external contract and validates the Event Hub boundary.
8. The server publishes only the `assets` subfolders of HMI layouts.

YAML, scripts, and Fabric configuration remain server-side. Changes to scenarios,
layouts, scripts, or Fabric options require an application restart.

The external folder is the only location for active operational definitions.
The repository template is a sanitized baseline for setup, review, and versioned
examples; it never contains active credentials.

The contract has a stricter rule than ordinary runtime configuration: its
domain shape is compiled into the application. Keep the template and external
copies semantically identical. After changing scalars or entity attributes,
update both copies and rebuild before restarting the application. Changing only
the external contract cannot change already compiled CLR types.

## Ralf chat

The `/chat` page uses the `RalfAI.Providers` package directly. The host first
reads the AI settings from the OntlyIndustrial external `appsettings.json`. If
`RALFAI_CONFIG_PATH` points to an existing Ralf configuration file, that file is
loaded afterward and can provide the same settings without copying credentials.
Example for Azure AI Foundry:

```json
{
  "AIProvider": "foundry",
  "AzureAIFoundry": {
    "Endpoint": "https://<resource>.openai.azure.com",
    "ApiKey": "<secret>",
    "DefaultModel": "industrial",
    "ContextModels": { "industrial": "industrial" },
    "Models": { "industrial": { "ModelId": "<deployment-name>" } }
  }
}
```

The prompt is stored in `Chat/system-prompt.md`. The Ralf client is created by
the `RalfAI.Providers` NuGet package. Without an AI provider, the UI shows
`DETERMINISTIC FALLBACK`: questions still work without AI generation. Hovering
that status shows a safe diagnostic for missing required settings.

The equivalent environment-variable names are `AIProvider`,
`AzureAIFoundry__Endpoint`, `AzureAIFoundry__ApiKey`, and
`AzureAIFoundry__Models__industrial__ModelId`. Ralf-prefixed variants such as
`RALFAI_AzureAIFoundry__ApiKey` are also supported. Environment variables take
precedence over the JSON files.

## Industrial Explorer

The `/explore` page queries Eventhouse through the official Kusto client. The
same read-only answers are available under `/api/explorer`. When no Query URI is
configured, both the page and API explicitly report `preview` mode.

Set these values in the external `Fabric` configuration block:

```json
{
  "FabricQueryUri": "https://<query-endpoint>.kusto.data.microsoft.com",
  "FabricDatabase": "OntlyIndustrial",
  "FabricCredentialMode": "ServicePrincipal",
  "FabricTenantId": "<Fabric tenant>",
  "FabricClientId": "<Fabric service principal client id>",
  "FabricClientSecret": "<Fabric service principal secret>"
}
```

`FabricQueryUri` is the **Query URI** copied from the KQL database page, not the
ingestion endpoint. Without it, the page remains available in preview mode and
clearly labels the displayed result as the previously verified sample.

The project uses a Kusto client version that natively recognizes the newer
`*.z[0-9].kusto.fabric.microsoft.com` endpoints. Endpoint validation remains enabled.

The `Fabric*` settings are separate from the general `Azure*` credentials.
Event Hub and Schema Registry can remain in their tenant, while queries
authenticate against the tenant that hosts Fabric. If dedicated Fabric query
credentials are absent, the application reuses the general credentials for
backward compatibility. The query identity needs read access to the database.

## Secrets

The external file keeps credentials out of the project, but it is still a
plain-text file. On shared machines, restrict NTFS permissions and prefer
environment variables or a secret store for `AzureClientSecret` and
`SharedAccessKey`.

## Precedence

The OntlyIndustrial external configuration is added after the local
`appsettings.json`. A file referenced by `RALFAI_CONFIG_PATH` is then added for
AI settings. `RALFAI_`-prefixed and standard environment variables are loaded
last, allowing production secrets to remain outside all JSON files.
