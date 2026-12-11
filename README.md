# OntlyIndustrial

OntlyIndustrial is a laboratory for **queryable industrial simulation**.
PySharp defines the experiment, Ontly governs the entity and event contract,
Microsoft Fabric preserves and contextualizes observations, and Ralf makes
verified questions available through chat without exposing arbitrary KQL.

## Before technology: why ontology

In philosophy, *ontology* studies what exists and the fundamental ways in which
things can be. The question predates the term: Aristotle called the study of
being qua being "first philosophy." Knowledge engineering turns the same idea
into an operational practice. An ontology makes a conceptualization explicit by
stating which concepts we recognize, which properties they have, and which
relationships are meaningful.

This is the reason for the experiment. A value such as `13.1 A` is only a
measurement until we know it belongs to motor M02, M02 drives C01, P004 was in
its zone, and that package was later loaded onto T01. Ontology moves these
assumptions out of code and out of the observer's head. It creates a shared
language in which data, people, and software can discuss the same industrial world.

The responsibilities remain distinct:

- Ontology declares what exists in the domain and what relationships mean.
- Graph materializes and makes instance relationships navigable.
- Digital Twin contextualizes operational state, properties, and time series.
- Queries verify what occurred in a specific run.

### From ontology to Digital Twin

Ontology defines the domain vocabulary: entity types, properties,
relationships, and constraints. The Digital Twin uses that vocabulary to
represent concrete instances and bind them to static data, time series, and
events. Ontology states what may exist in the model; the twin shows the state
of a specific instance during operation.

### From Azure IoT to Fabric RTI and Fabric IQ

This sequence expands the perspective rather than replacing one platform with another:

- Azure IoT connects and manages devices, edge systems, and physical-world streams.
- Fabric Real-Time Intelligence ingests, stores, queries, and acts on data in motion.
- Fabric IQ organizes data in business language and provides governed context to users and agents.

The laboratory spans all three layers. The simulation and Event Hub produce
signals, RTI preserves temporal evidence, and Ontology plus Fabric IQ make
observations queryable through shared concepts.

Introductory sources: [Aristotle's Metaphysics](https://plato.stanford.edu/entries/aristotle-metaphysics/), [Tom Gruber, Ontology](https://tomgruber.org/writing/definition-of-ontology.pdf), [W3C OWL 2 Primer](https://www.w3.org/TR/owl-primer/), [Azure Digital Twins](https://learn.microsoft.com/en-us/azure/digital-twins/overview), [Fabric Real-Time Intelligence](https://learn.microsoft.com/en-us/fabric/real-time-intelligence/), and [Fabric IQ](https://learn.microsoft.com/en-us/fabric/iq/get-started-with-fabric-iq).

## The story

The producer sends only M01 and M02 current, C01 speed, P001-P004 position, and
`PackageEntered`, `PackageExited`, and `PackageLoaded` events.

Weight, zones, and topology remain master data. No message already contains the
Package-Motor-Conveyor-Truck answer. Correlation emerges by combining RunId,
timestamp, position, current, weight, and events.

## Canonical scenario

Scenario and interface are separate objects:

- `$(configFolder)\Scenarios\conveyor-line\simulator.yaml` describes the plant, entities, and relationships.
- `$(configFolder)\Scenarios\conveyor-line\behavior.py` computes the simulation with PySharp.
- `$(configFolder)\Hmi\conveyor-line\layout.yaml` describes scenes, panels, visuals, boundaries, sprites, and movement.
- `$(configFolder)\Hmi\conveyor-line\layout.csx` maps live state to graphical coordinates.

They currently run in the same process to keep the demo simple. The simulator
can later move to a worker without changing the HMI layout.

All mutable configuration lives outside the repository under `$(configFolder)`.
The Web application's `appsettings.json` stores only the external root path.

| Object | Configuration |
|---|---|
| Conveyor | C01, 10 m, nominal speed 1.20 m/s |
| Motors | M01 [0,5 m), M02 [5,10 m), nominal current 5 A |
| Packages | P001 6 kg, P002 14 kg, P003 9 kg, P004 18 kg |
| Truck | T01 |

Each start creates a new `RunId`. The simulator starts idle, publishes each
event once, and stops when every package reaches T01.

## Digital Twin dashboard

The Web page uses switchable HMI scenes. `CONVEYOR LINE` is currently available.
The layout comes from YAML rather than the Razor component. The high-resolution
spritesheet lives beside the layout under
`$(configFolder)\Hmi\conveyor-line\assets\images\`. Shadows use hatching and
assets preserve real alpha. `assets/SPRITESHEET.md` documents the cell map.

The producer uses one JSON envelope. `Fabric:IncludeNullFields=true` keeps every
field, including `null` values, to stabilize Eventstream schema inference. Set
it to `false` and restart the Web application to omit null fields.

`Motor`, `Conveyor`, `Package`, and `Truck`, together with their scalar value
objects, are generated from the Ontly contract by the `Ontly.Generators` NuGet
analyzer. The Fabric adapter unwraps those values into the existing envelope,
so this domain change does not alter the Eventstream contract.

## Local startup

Prerequisites: .NET SDK 10, the local NuGet feed containing
`Ontly.Domain`, `Ontly.CSharp`, and `Ontly.Generators` version `0.1.0`, and
`RalfAI.Providers` version `1.0.0`, plus the PySharp repository at the sibling
path used by `ProjectReference`. Ontly and Ralf are consumed through packages;
the Ontly Roslyn analyzer generates the core domain during the build.

```powershell
dotnet restore
dotnet build OntlyIndustrial.slnx
dotnet test OntlyIndustrial.slnx
dotnet run --project src/OntlyIndustrial.Web
```

The Web experiences are:

- `/`: simulator, Eventstream configuration, and live HMI
- `/explore`: `RunId` selection, analytical answer, and evidence trail
- `/chat`: open Ralf conversation grounded in all verified evidence available for the selected run

External clients can use the read-only API:

- `GET /api/explorer/status`
- `GET /api/explorer/runs`
- `GET /api/explorer/questions`
- `GET /api/explorer/runs/{runId}/answers/{questionId}?truckId=T01`
- `GET /api/explorer/runs/{runId}/package-impact?truckId=T01`

The page, API, and chat share one application service and the same parameterized
queries. Clients do not duplicate KQL logic. In AI mode, chat does not classify
the prompt into one predefined question: it executes every verified question
executor, gives their evidence sets and the original prompt to Ralf, and asks
Ralf to combine only relevant facts. Unsupported questions produce an explicit
evidence gap. Without an AI provider, the deterministic single-question matcher
remains available as a fallback. Every answer distinguishes `Observed /
Correlated / Estimated` evidence.

To connect `/explore` to Eventhouse, set `Fabric:FabricQueryUri` and
`Fabric:FabricDatabase` in external configuration. Without a Query URI, the
page uses a declared preview of the verified result. If Eventhouse is in another
tenant, also configure `Fabric:FabricCredentialMode` and the `Fabric:Fabric*`
fields. This does not replace Event Hub and Schema Registry credentials.

The UI has two modes:

- `CONFIGURATION`: register the schema and send a complete record to verify contract and routing
- `DIGITAL TWIN`: choose the HMI scene, start or stop the run, or send the current snapshot

Fabric endpoints and credentials live in `$(configFolder)\appsettings.json`.
For shared environments, override them through environment variables or a secret store.

## Fabric path

The `fabric/` folder contains the only supported sequence, from
`00-preflight.kql` through `10-fabric-iq-model.md`.

1. Eventstream separates Configuration, Telemetry, and BusinessEvent.
2. Eventhouse preserves raw data and feeds five typed tables.
3. OneLake exposes typed tables to the Lakehouse through shortcuts.
4. The Lakehouse adds master data, topology, and derived relationships.
5. Digital Twin Builder and Ontology bind the sources.
6. Graph navigates topology, while KQL resolves temporal correlation.

The final question is:

> Which package loaded onto T01 had the largest estimated current contribution, and in which motor zone was its peak observed?

```kusto
let runId = LatestSimulationRun();
PackageImpactByTruck('T01', runId)
| sort by EstimatedContributionAmps desc, PeakCurrentAmps desc
| take 1
```

Verified result: `P004`, 18 kg, estimated contribution `5.4 A`, in zone `M02`,
where the observed total peak was `13.1 A` at approximately `9.28 m`.
Digital Twin Builder and Graph were refreshed after the new simulation. Graph
`loadedOn` relationships can repeat because the source preserves history by
`RunId`; temporal queries always isolate the selected run.

## Documentation

- `architecture.md`: components, data flow, and semantic boundary
- `event-model.md`: contract 1.1 and correlation rules
- `fabric-setup.md`: workspace installation and migration
- `demo.md`: live demo runbook
- `session.md`: session structure, timing, and presenter notes
- `scenario-authoring.md`: YAML format, scripts, and procedures for new scenarios and HMIs
- `definition-layer.md`: PySharp, Ontly, and Ralf as the external definition layer
- `configuration.md`: external configuration, precedence, and secret management
- `next.md`: application evolution through APIs, Blazor, and controlled chat
- `to-do.md`: current checklist for Eventhouse, Digital Twin Builder, automation, and verification

Current presentations:

- `artifacts/OntlyIndustrial-technical-iq-final.pptx`: technical black-and-white deck from ontology origins through Digital Twin, RTI, and Fabric IQ
- `artifacts/OntlyIndustrial-story-iq-final.pptx`: narrative path, entity by entity and query by query, in the same visual style

Earlier files remain only as unchanged revision sources, not presentation versions.
The narrative script is `artifacts/OntlyIndustrial-story.md`.
