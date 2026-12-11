# Exploring industrial simulation

Narrative script for `OntlyIndustrial-story-iq-final.pptx`.

The journey combines five experiments. IndustrialSimExperiments builds the
physical world. PySharp makes definitions programmable. Ontly makes contracts
explicit. Microsoft Fabric preserves and contextualizes observations. Ralf
makes verified questions conversational. TheMESThing keeps the destination in
view: operational decisions rather than only a technical demo.

## Prologue: the ontological question

Before the industrial question comes an older one: **what exists?** Aristotle
frames it as the study of being qua being. Modern philosophy later gives it the
name ontology, and knowledge engineering turns it into an explicit specification
of a shared conceptualization.

This origin is not a historical curiosity. Declaring Conveyor, Motor, Package,
and Truck as entities, `drives`, `travelsOn`, and `loadedOn` as relationships,
and position and current as time-varying properties defines the world discussed
by the simulation, Fabric, Digital Twin, and Ralf.

The first five slides establish the reason for the journey:

| Slide | Idea to explain |
|---:|---|
| 1 | Exploring industrial simulation |
| 2 | The origin of ontology: the question "what exists?" |
| 3 | Why it matters: making domain assumptions explicit |
| 4 | From ontology to Digital Twin: vocabulary becomes stateful instances |
| 5 | Azure IoT, Fabric RTI, and Fabric IQ: from signal to operational context |

The chapter numbering below describes the original sequence. In the current
deck, chapter slides move forward by four positions after the cover.

## Thesis

The infrastructure does not exist to complicate a simple answer. It composes a
verifiable answer when facts have different grains: identity, master data,
measurements, events, topology, and time.

The guiding question is:

> M02 reaches 13.1 A. Which packages were in its zone, which were loaded onto
> T01, and which had the largest estimated contribution?

## Chapter 1: entities and observations

| Slide | Idea to explain | Evidence |
|---:|---|---|
| 1 | Exploring industrial simulation | build worlds, observe them, question them |
| 2 | The peak does not identify a package | M02 = 13.1 A total zone signal |
| 3 | The answer requires five pieces of evidence | RunId, time, zone, weight, loading |
| 4 | One table is insufficient | telemetry and events have different grains |
| 5 | Journey map | entities, meaning, twin, query, consumption |
| 6 | Chapter opening | real objects come first |
| 7 | Conveyor C01 | stable ID, 10 m, nominal 1.20 m/s |
| 8 | Selecting the run | `LatestSimulationRun()` |
| 9 | Observing C01 | speed over time |
| 10 | Motors M01/M02 | static zones, temporal current |
| 11 | Finding the peak | maximum `CurrentAmps` by motor |
| 12 | Packages P001-P004 | static weight, temporal position |
| 13 | Observing position | `PackageTelemetryView(runId)` |
| 14 | Truck T01 | static entity, loading as an event |
| 15 | Verifying loading | four events in a complete run |
| 16 | Checkpoint | identity, context, and observations remain distinct |

Opening queries:

```kusto
print RunId=LatestSimulationRun()

let runId = LatestSimulationRun();
MotorTelemetryView(runId)
| summarize Peak=max(CurrentAmps) by MotorId
| order by Peak desc
```

## Chapter 2: Ontology and Graph

| Slide | Idea to explain | Answer |
|---:|---|---|
| 17 | Chapter opening | give data a language |
| 18 | Why Ontology | defines entities, keys, properties, and verbs |
| 19 | Entity-by-entity construction | ConveyorId, MotorId, PackageId, TruckId |
| 20 | Binding | connects the concept to its source and preserves provenance |
| 21 | Relationships | `drives`, `travelsOn`, `loadedOn` |
| 22 | Why Graph | navigate paths and dependencies |
| 23 | GQL query | Motor-Conveyor-Package-Truck |
| 24 | Repeated edges | `loadedOn` keeps one row per RunId |
| 25 | Graph limitation | topology does not select an instant |
| 26 | Checkpoint | semantics and time cooperate without becoming the same thing |

```gql
MATCH (m:Motor)-[:drives]->(c:Conveyor)
      <-[:travelsOn]-(p:Package)
      -[:loadedOn]->(t:Truck)
RETURN p.PackageId, m.MotorId, c.ConveyorId, t.TruckId
```

With one `loadedOn` relationship per package, the path produces eight rows.
With `R` complete runs, the historical source can produce `8 × R` paths. This
does not prove that both motors affected the package at the same instant.

## Chapter 3: Digital Twin Builder

| Slide | Idea to explain | Answer |
|---:|---|---|
| 27 | Chapter opening | from vocabulary to operational view |
| 28 | Why Digital Twin | combines instances, properties, series, and relationships |
| 29 | Static mappings | create instances first |
| 30 | Temporal mappings | connect series through ID and Timestamp |
| 31 | Contextualization | property joins create operational relationships |
| 32 | Explore | ask about the state of an instance |
| 33 | SQL query | inspect `dom.relationships` |
| 34 | Comparison | Eventhouse, Ontology, Graph, and Twin have different roles |

The Digital Twin aggregates operational context. It is not a universal question
engine. It is useful for exploring P004, its properties, its series, and its
neighbors. Complex temporal correlation remains an explicit analytical query.

```sql
SELECT RelationshipName, COUNT(*) AS Links
FROM dom.relationships
GROUP BY RelationshipName
ORDER BY RelationshipName;
```

## Chapter 4: observation queries

| Slide | Idea to explain | Answer |
|---:|---|---|
| 35 | Chapter opening | every query follows the same RunId |
| 36 | Reusable function ladder | each function resolves one small step |
| 37 | `PackageMotorSamples` | position, zone, and current at the same time |
| 38 | Temporal relationship query | what Graph cannot assert |
| 39 | `PackageJourney` | entry, exit, and loading |
| 40 | `PackageImpactByTruck` | final answer sorted by two criteria |
| 41 | Result | P004, 18 kg, estimated 5.4 A, M02, observed 13.1 A |
| 42 | Correct reading | observed, correlated, and estimated remain distinct |
| 43 | Evidence chain | every layer contributes without hiding the source |

```kusto
let runId = LatestSimulationRun();
PackageImpactByTruck('T01', runId)
| sort by EstimatedContributionAmps desc, PeakCurrentAmps desc
| take 1
| project PackageId, WeightKg, EstimatedContributionAmps, MotorId,
    PeakCurrentAmps, PositionAtPeakMeters, PeakAt, LoadedAt
```

`top 1 by` does not accept the second key after the comma. For multi-column
ordering, use `sort by ...` followed by `take 1`.

## Chapter 5: definition and consumption

| Slide | Idea to explain | Proposal |
|---:|---|---|
| 44 | Chapter opening | reuse verified questions |
| 45 | PySharp | scenario and question catalog are external definitions |
| 46 | Ontly | entities and events share an explicit contract |
| 47 | API and Blazor | Run Explorer, date, RunId, and evidence chain |
| 48 | Ralf | chat with controlled tools rather than arbitrary queries |
| 49 | Cooperation | definition, observation, context, conversation |
| 50 | Summary | each technology answers a family of questions |
| 51 | Closing | same data, more answered questions |

Available application contracts:

```text
GET /api/runs/{runId}/impact?truckId=T01
GET /api/assets/package/P004
GET /api/assets/package/P004/relationships
```

Every answer reports `RunId`, source, timestamp, unit, and its `observed`,
`correlated`, or `estimated` classification. `/chat` calls the same service,
preserves the RunId, and displays evidence. Ralf receives the open prompt and
combines evidence from the verified C# executors without generating arbitrary
KQL. If the evidence does not support an answer, it describes what is missing.

## Closing statement

Eventhouse preserves what happened. Ontology establishes what it means. Graph
shows how it is connected. The Digital Twin makes operational state explorable.
KQL composes the evidence over time. APIs, the portal, and chat make the same
knowledge consumable without duplicating domain logic.
