# OntlyIndustrial repository rules

This document is the working agreement for code, configuration, data, queries,
documentation, and presentations in this repository.

## Language and naming

- Write Markdown documentation and first-party source-code comments in English.
- User-interface copy may remain localized when it is part of the Italian demo.
- Keep domain identifiers, event names, relationship names, table names, and KQL
  function names stable unless a migration is explicitly planned.
- Use `Fabric` in user-facing names for Fabric services; use `Kusto` only when it
  identifies the query language, SDK, or a technical protocol.

## Configuration and secrets

- Keep operational configuration outside the application source tree. The active
  root is selected with `OntlyIndustrial:ConfigurationRoot`.
- Treat [`ops/config`](ops/config/README.md) as a sanitized, version-controlled
  template. It is not the active configuration directory.
- Never commit passwords, client secrets, connection strings, access keys,
  production endpoints, tenant IDs, application IDs, workspace IDs, database
  IDs, or other environment-specific identifiers.
- Store secrets in environment variables or an approved secret store. If a local
  external JSON file is used for development, restrict its filesystem permissions.
- Keep Event Hubs credentials separate from Fabric query credentials. They may
  belong to different Microsoft Entra tenants and service principals.
- Restart the application after changing external YAML, scripts, prompts,
  contracts, layouts, or connection settings.

## Ownership of definitions

- PySharp scripts define simulation behavior and the supported question catalog.
- Ontly contracts define the domain vocabulary and the Event Hub message boundary.
- Generate core domain entities and scalar value objects with the
  `Ontly.Generators` NuGet analyzer. Do not reintroduce handwritten duplicates.
- Keep the build-time contract in `ops/config` and the active external contract
  semantically aligned; rebuild whenever their domain shape changes.
- C# owns hosting, security, the simulation clock, `RunId`, transport, validation,
  and allow-listed query executors.
- HMI geometry is defined in YAML; the current snapshot-to-layout mapping remains
  in the explicitly referenced C# script until it is deliberately migrated.
- Keep all mutable demo and scenario definitions beneath the external
  configuration root, using the same structure as `ops/config`.

## Semantic boundaries

- The ontology defines the shared vocabulary: entity types, properties, and
  relationship meanings.
- The graph describes persistent topology and navigable business context.
- The digital twin binds that model to identifiable instances and current state.
- Eventhouse stores observations over time; KQL reconstructs and proves temporal
  facts for a selected run.
- Ralf provides a conversational interface over verified tools and evidence.
- Always label a result as **observed**, **correlated**, or **estimated**. Never
  present correlation or estimation as a directly observed fact.
- Do not create a persistent `affectedBy` relationship between packages and motors:
  their interaction depends on position, time, and simulation run.

## Events and identity

- Every event must carry `MessageType`, `SchemaVersion`, `RunId`, and `Timestamp`.
- Entity identifiers must match across master data, telemetry, business events,
  ontology instances, graph nodes, and query functions.
- Use `RunId` and event time in every temporal correlation. Repeated entity IDs
  across different runs are expected and are not duplicates by themselves.
- Emit `PackageLoaded` once per package per run. If replay or ingestion can be
  repeated, deduplicate by the appropriate business key before deriving state.
- Keep source events immutable; build corrected or enriched interpretations as
  derived data rather than rewriting the observation.
- Unwrap generated Ontly scalars only at explicit adapters. The Fabric adapter
  must preserve the established flat JSON field names, order, primitive types,
  timestamp representation, and configured null-field behavior.

## Queries, APIs, and AI

- Expose parameterized, allow-listed question executors. Do not accept arbitrary
  KQL from a browser, API caller, or language model.
- A question response must include its evidence source, selected `RunId`, relevant
  timestamp, units, and evidence classification where applicable.
- Ralf receives the original prompt and may synthesize across the evidence returned
  by all supported executors. It must not generate KQL or invent entities,
  measurements, relationships, or causal claims.
- When evidence is missing or ambiguous, return that limitation explicitly.
- Keep deterministic query execution independent from the optional AI provider so
  the explorer remains useful when the model is unavailable.

## Refreshing a simulation run

1. Start a new simulation and record its `RunId`.
2. Verify ingestion counts, timestamps, entity IDs, and expected event types.
3. Wait for streaming shortcuts or mirrored tables to catch up.
4. Recompute run-scoped derived data and diagnostics.
5. Refresh Digital Twin instances and relationships from the intended sources.
6. Refresh the graph only after the twin data is current; avoid overlapping jobs.
7. Run the supported demo queries for that `RunId` and retain their evidence.

Do not delete earlier observations merely because another run exists. Filter by
`RunId`, and remove historical data only through an explicit retention decision.

## Change discipline

- Preserve unrelated user changes and avoid destructive source-control operations.
- Keep the repository template sanitized whenever the external configuration
  evolves.
- Update the relevant architecture, configuration, demo, session, and story
  documents when behavior or responsibilities change.
- Keep presentations black and white, with the established line-art/comic visual
  language and enough explanation to teach the story step by step.
- Build and run proportionate validation after implementation changes. For pure
  configuration-template edits, validate JSON/YAML syntax and scan for secrets.
