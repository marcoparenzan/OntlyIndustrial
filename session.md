# OntlyIndustrial session

## Format

Proposed duration: 50-60 minutes, including a 12-15 minute live demo.

The session is designed for learning through the story. It starts with an
operational question, introduces entities one at a time, runs one query for each
new idea, and only then introduces Ontology, Graph, and Digital Twin Builder.

Before the industrial case, it introduces the origin of ontology. The
philosophical question "what exists?" becomes a design decision: which entities,
properties, and relationships do we recognize in the domain? This explains why
the project cannot be reduced to tables and joins.

The prologue then moves from model to instances. Ontology supplies the
vocabulary, while the Digital Twin represents concrete objects with state and
history. A second map places the project across Azure IoT, Fabric Real-Time
Intelligence, and Fabric IQ. The three layers cooperate and answer different
questions about connection, observation, and meaning.

## Guiding question

> M02 reaches 13.1 A. Which packages were in its zone, which were loaded onto
> T01, and which had the largest estimated contribution?

The question requires `RunId`, timestamp, position, zone, current, weight, and
loading data. No table contains the complete answer.

## Narrative sequence

| Chapter | Content | Question it prepares |
|---|---|---|
| Origin | from being qua being to explicit conceptualization | what do we assume exists? |
| Interest | visible and debatable domain assumptions | why do we need a shared language? |
| Twin | instances, state, and relationships based on the vocabulary | what is happening to concrete objects? |
| Evolution | Azure IoT, Fabric RTI, and Fabric IQ | how do we move from signal to context? |
| The case | M02 peak and required evidence | why is one table insufficient? |
| Entities | Conveyor, Motor, Package, Truck | what is identity and what changes? |
| Observations | telemetry, events, RunId, timestamp | what happened? |
| Ontology | shared keys, properties, and verbs | what does the data mean? |
| Graph | `drives`, `travelsOn`, `loadedOn` | how are assets connected? |
| Digital Twin | contextualized instances, series, relationships | what is the operational state? |
| KQL | functions and space-time correlation | how is a verifiable answer built? |
| Definition | PySharp and Ontly | what can change and what must remain a contract? |
| Consumption | API, Blazor, and Ralf chat | how can questions be reused? |

## Storytelling rules

1. Always show the `RunId` before temporal queries.
2. Separate static properties, observations, events, and inferences.
3. State that `13.1 A` is a total zone measurement.
4. State that `5.4 A` is an estimate: `18 kg × 0.30 A/kg`.
5. Present Graph as topology, not temporal proof.
6. Present the Digital Twin as an operational context aggregator, not an engine that automatically chooses queries.
7. Show that PySharp defines the experiment while Ontly defines data crossing the boundary.
8. Ask Ralf an already verified question and open the evidence trail.

## Culminating query

```kusto
let runId = LatestSimulationRun();
PackageImpactByTruck('T01', runId)
| sort by EstimatedContributionAmps desc, PeakCurrentAmps desc
| take 1
| project PackageId, WeightKg, EstimatedContributionAmps, MotorId,
    PeakCurrentAmps, PositionAtPeakMeters, PeakAt, LoadedAt
```

Verified result: `P004`, 18 kg, estimated `5.4 A`, `M02`, total peak `13.1 A`,
position approximately `9.28 m`.

## Presenter material

- `artifacts/OntlyIndustrial-story-iq-final.pptx`: black-and-white teaching deck with speaker notes
- `artifacts/OntlyIndustrial-story.md`: detailed narrative script
- `artifacts/OntlyIndustrial-technical-iq-final.pptx`: complete technical reference in the same style
- `demo.md`: operational runbook for the live demo

## Suggested closing

"Questions drive the architecture. Eventhouse preserves what happened,
Ontology establishes what it means, Graph shows how it is connected, and the
Digital Twin makes operational state explorable. KQL combines the evidence over
time. APIs, the portal, and chat then reuse the same answer."
