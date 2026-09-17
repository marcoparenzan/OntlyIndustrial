# Guided demo

Recommended duration: 12-15 minutes. Prepare Eventstream, shortcuts, bindings,
and the query editor in advance. Run a new simulation during the session to
obtain an easily recognizable RunId.

## Opening: from the philosophical question to the industrial domain

Open with: "What exists in the world we want to observe?" Ontology began as an
inquiry into being and became, in computer science, a way to declare shared
concepts and relationships. Connect the question to the case immediately:
`13.1 A` does not identify a motor, package, or truck by itself. The model must
make those objects and the relationships required to interpret the measurement explicit.

State the personal motivation: the goal is to build simulations that can be
questioned about their meaning, rather than merely observed as streams of numbers.

Then show the two conceptual transitions. Ontology defines the model and the
Digital Twin represents its operational instances. Azure IoT connects the
physical world, Fabric RTI stores and queries events, and Fabric IQ adds the
shared vocabulary that can also ground agent questions.

## Preparation

- Open the Web application in `CONFIGURATION` mode.
- Open `$(configFolder)\Scenarios\conveyor-line\simulator.yaml`, `behavior.py`,
  and `$(configFolder)\Hmi\conveyor-line\layout.yaml` in separate tabs.
- Open a KQL queryset with `03-diagnostics.kql` and `04-demo.kql`.
- Open Digital Twin Builder on the asset view.
- Open Graph with `08-graph.gql`.
- Configure the Lakehouse and shortcuts in advance.
- Run notebook 06 against the fallback run. For the live run, use **Run now**
  after the shortcuts display the new RunId.

## Live sequence

### 1. Ontology and contract, 2 minutes

Distinguish the concept from the format. Ontology decides what Motor or
`drives` means; the contract decides how that information crosses a boundary.
Show the configuration message. Explain that it populates every field to verify
integration but does not represent real telemetry. Send it and show the row in
`ConfigurationMessages`.

### 2. Scenario and HMI, 3 minutes

Show `simulator.yaml` first: objects, relationships, and physical parameters.
Then show `behavior.py`, which defines the experiment with PySharp. Show
`layout.yaml`: the `CONVEYOR LINE` scene, X/Y coordinates, spritesheet, and
linear position mapping. Explain `boundary` as `x`, `y`, `width`, `height`, and
`anchor`, separate from the `sprite` cell. The scripts receive different
contexts and share a process only for operational simplicity.

### 3. Simulation, 2 minutes

Switch to `DIGITAL TWIN` and start the run. Select a package in the comic-style
board and show position, motor current, telemetry, and relationships changing
together. Each run creates a new `RunId` and stops automatically.

### 4. Eventhouse, 3 minutes

Show `Telemetry` and `BusinessEvents`, then the five typed tables. Run the
diagnostics for the latest RunId. The producer never publishes a Package-Motor relationship.

### 5. Digital Twin and Ontology, 3 minutes

In Digital Twin, show speed, current, and position series. In Ontology, show
entity types, properties, and relationships. `drives`, `travelsOn`, and
`loadedOn` persist. The motor associated with a package remains a temporal inference.

### 6. Graph, 2 minutes

Run the complete-path query. Show how a package connects the conveyor and truck.
The two motors in the path are topology candidates, not the temporal answer.

If `loadedOn` appears more than once for the same Package-Truck pair, show
`RunId`: `PackageLoadedOnTruck` preserves history. With `R` complete runs, the
full path can produce `8 × R` rows rather than only eight.

### 7. KQL answer, 3 minutes

Run the last blocks of `04-demo.kql` in order. The function combines RunId and
timestamp, position and motor zone, observed current, master-data weight, and
the loading event for T01.

Finish with `sort by EstimatedContributionAmps desc, PeakCurrentAmps desc`,
followed by `take 1`. P004 has the largest modeled contribution. Also show
`PeakCurrentAmps` and explain that it represents the zone's total signal.

## Recovery plan

If the live stream is not yet visible in OneLake, complete KQL in Eventhouse and
use data from the previous run for Digital Twin and Graph. If Event Hubs receives
nothing, use `SEND CURRENT SNAPSHOT` and inspect `LastError` in the UI. Do not
change bindings or schemas during the live section.

## Closing message

The simulator publishes small, verifiable facts. Fabric preserves time, adds
context, makes relationships explicit, and lets users and agents question the
same operational model.

### 8. Application consumption, 3 minutes

Open `/explore` to show the answer, date, RunId, and evidence trail. Then open
`/chat`, ask the same question in natural language, and show Ralf selecting a
controlled question. Highlight `behavior.py`, `Questions/questions.py`,
`Chat/system-prompt.md`, and the Ontly contract. Complexity lives in readable
definitions instead of being hidden in the prompt.

## After the demo

Use `next.md` to discuss timelines, run comparison, authentication, and the
next Ontly boundary: deciding whether generated message DTOs can replace the
transport adapter without changing the established Fabric envelope.
