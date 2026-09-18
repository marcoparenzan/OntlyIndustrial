# Sanitized configuration template

This directory mirrors the external OntlyIndustrial configuration without
environment-specific values or credentials. It is safe to use as a starting
point. Most files are not loaded directly by the application, but
`Contracts/industrial.contract.yaml` is deliberately consumed at build time by
the `Ontly.Generators` analyzer.

## Create a local configuration

1. Copy this directory to a location outside the repository.
2. Replace every `<PLACEHOLDER>` in `appsettings.json` with values for the target
   environment.
3. Add the HMI spritesheet described in
   `Hmi/conveyor-line/assets/images/README.md`.
4. Point `OntlyIndustrial:ConfigurationRoot` in the Web host configuration to the
   copied directory.
5. Prefer environment variables or a secret store for connection strings and
   client secrets.
6. Restart the application after changing any definition.

For Ralf, populate the `AzureAIFoundry` placeholders or set
`AzureAIFoundry__Endpoint`, `AzureAIFoundry__ApiKey`, and
`AzureAIFoundry__Models__industrial__ModelId` as environment variables. An
existing Ralf configuration can instead be reused by setting
`RALFAI_CONFIG_PATH` to its absolute path; no AI secret then needs to be copied
into this configuration root.

When the contract shape changes, update this template and the external copy,
then rebuild before restarting. The generated CLR domain comes from this copy;
the active external copy provides runtime boundary validation.

Example directory layout:

```text
<configuration-root>/
  appsettings.json
  Chat/system-prompt.md
  Contracts/
  Hmi/conveyor-line/
  Questions/questions.py
  Scenarios/conveyor-line/
```

`behavior.py` is the canonical PySharp scenario implementation. The adjacent
`behavior.csx` is retained as a compatibility/reference implementation. The HMI
still uses `layout.csx`, as declared by `layout.yaml`.

## Security

Never commit a populated copy of `appsettings.json`. In particular, do not commit
tenant IDs, client IDs, client secrets, Event Hubs connection strings, Fabric
query endpoints, or database identifiers.
