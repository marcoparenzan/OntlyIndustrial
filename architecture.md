# OntlyIndustrial architecture

## Ontological premise

The architecture starts with a question that precedes technology: **which
things do we recognize in our industrial world?** Classical philosophy asks
this as a question about being. Knowledge engineering turns it into an explicit
specification of the concepts shared by the system.

OntlyIndustrial begins with Conveyor, Motor, Package, Truck, measurements,
events, and relationships with precise identities. This choice does not yet
describe current state or prove a temporal correlation. It provides a stable
vocabulary that allows Graph, Digital Twin, and KQL to compose answers without
assigning different meanings to the same data.

The practical value is that ontology makes inspectable decisions that would
otherwise remain scattered across schemas, code, joins, and naming conventions.

## Ontology, twin, and data platform

Ontology logically precedes the Digital Twin. It defines allowed types and the
meaning of relationships. The twin instantiates that model, binds records to
identities, and maintains properties and time series in operational context.

The technology chain then expands the field of observation:

```text
Azure IoT          Fabric Real-Time Intelligence          Fabric IQ
devices            events, time, queries, actions         semantics and agents
edge, connectivity Eventstream, Eventhouse, KQL           Ontology, Graph, Data Agent
```

The three layers cooperate. Azure IoT brings the physical world to the cloud.
RTI makes signals historical and queryable. Fabric IQ connects them to entities,
relationships, rules, and questions expressed in the organization's language.

## Principle

The simulator is the source of truth for the scenario. The contract transports
observations and transitions, while Fabric builds context and meaning. This
separation exposes the distinct value of Real-Time Intelligence, Digital Twin
Builder, Ontology, and Graph.

## Local components

The solution contains one executable project. Folders preserve logical
boundaries without introducing premature libraries.

| Area in `OntlyIndustrial.Web` | Responsibility |
|---|---|
| `Domain/` | runtime aggregates around Ontly-generated entities and scalars |
| `Scenarios/` | scenario host, catalog, and PySharp adapter |
| `Simulation/` | deterministic execution and run `RunId` |
| `Fabric/` | Ontly contract, schema registry, Eventhouse queries, and Event Hubs publishing |
| `Exploration/` | configured questions, API, evidence trail, and Ralf chat |
| `Components/` | host and UI without industrial coordinates encoded in markup |

The core entity contract is compiled from
`ops/config/Contracts/industrial.contract.yaml` by the `Ontly.Generators` NuGet
analyzer. YAML, scripts, and images used at runtime are external configuration
under `$(configFolder)`.
`OntlyIndustrial:ConfigurationRoot` sets the root path. At startup, the Web
application also loads `$(configFolder)\appsettings.json`, which contains the
`Fabric` block. Credentials do not live in the project and are not published as
static Web assets.

## Two configurable objects

`IndustrialScenario` owns domain objects and physics. Its PySharp script receives
`Scenario`, `Elapsed`, `Conveyor`, `Motors`, `InitialPackages`, `Truck`, and
`Relationships`, then returns the simulated frame.

`HmiLayout` owns scenes, panels, visuals, asset references, percentage-based
coordinates, and movements. Its script receives `Layout`, `Scene`, `Snapshot`,
`Visuals`, and `Panels`, then returns dynamic graphical frame overrides.

The two objects share only entity IDs. This separation allows the simulator to
move into another process later.

## Data flow

```text
Web host
  |-- Ontly.Generators -> generated Motor, Conveyor, Package, Truck + scalars
  |-- external configuration root
  |     |-- HmiLayout YAML + layout.csx + assets
  |     |-- IndustrialScenario YAML + behavior.py
  |     |-- Questions/questions.py
  |     |-- Chat/system-prompt.md
  |     |-- Contracts/industrial.contract.yaml
  |     `-- Fabric appsettings.json
  |-- PySharp definition host -> DeterministicSimulator
  |-- Ontly boundary validation
            |
            v
Azure Event Hubs
            |
            v
Fabric Eventstream
  Configuration | Telemetry | BusinessEvent
            |
            v
Eventhouse raw tables
            |
            v
KQL update policies -> typed tables -> stored functions
            |
            v
OneLake availability -> Lakehouse shortcuts
            |
            +------> KQL temporal correlation
            |
            v
Lakehouse master data + derived relationships
            |
            +------> Digital Twin Builder -> dom views / Explore
            |
            +------> Ontology -> Graph -> GQL / Fabric IQ
            |
            +------> C# API -> Blazor Explorer / Ralf chat / Power BI
```

## Definition layer

PySharp describes what can change between experiments: simulation physics,
the question catalog, and eventually derived rules. The Web application exposes
a minimal API to scripts and builds immutable domain objects.

Ontly describes what crosses the boundary: entities, value objects, and
messages. During the build, its analyzer generates the core entity records and
scalar value objects. At startup, the external contract is loaded and compiled
again for boundary validation. Before publishing, each payload is checked
against its expected Ontly type. The Fabric adapter unwraps scalar values into
the existing flat envelope, so Eventstream mappings remain unchanged.

Ralf receives the original natural-language question together with the evidence
returned by every verified question executor for the selected run. It may combine
those evidence sets, but it cannot submit arbitrary KQL or introduce facts outside
them. When the evidence cannot answer the question, it identifies the gap. Without
an AI provider, the page uses a declared deterministic single-question matcher.

## Physical scenario

- C01 is 10 m long with a nominal speed of 1.20 m/s.
- M01 covers [0,5 m), and M02 covers [5,10 m).
- At 10 m, a package has left C01 and no longer affects M02.
- Zone current is `5 A + sum(WeightKg × 0.30)`.
- Speed decreases slightly according to the heaviest package.
- T01 emits no telemetry. The `loadedOn` relationship originates from `PackageLoaded`.

## Static and temporal data

| Nature | Examples | Primary system |
|---|---|---|
| Master data | weight, length, nominal current | Lakehouse |
| Topology | drives, travelsOn | Lakehouse and Ontology |
| Observations | current, speed, position | Eventhouse |
| Transitions | entered, exited, loaded | Eventhouse |
| Derived relationships | loadedOn, package in motor zone | Lakehouse / KQL |

`RunId` separates executions. `Timestamp` aligns observations from the same run.
Domain IDs remain the identity keys of entities.

Transport uses one `EventEnvelope` for Configuration, Telemetry, and
BusinessEvent. Non-applicable properties remain `null` when
`Fabric:IncludeNullFields` is enabled. Eventstream therefore sees a stable
schema without changing the narrow nature of operational records.

## Semantic boundary

`drives`, `travelsOn`, and `loadedOn` become persistent edges. `loadedOn` keeps
history by `RunId`, so the same Package-Truck pair can appear multiple times.
The Package-Motor relationship varies with position and time, so it remains a
KQL function. A static `affectedBy` edge would misrepresent the process.

Digital Twin Builder and Ontology are separate items. They share domain keys,
but mappings, flows, and refreshes are not automatically synchronized. An
application API can orchestrate their reads together with KQL and expose
parameterized questions to Blazor or chat without offering arbitrary queries to clients.
