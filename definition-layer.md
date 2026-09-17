# Definition layer

## Origin of the concept

Ontology originates in reflection on what exists. Aristotle describes the
study of "being qua being"; the term *ontology* became established later in
modern philosophy. Computer science adopted the concept to make a
conceptualization explicit: which objects we assume exist, how we classify
them, and which relationships we allow among them.

This transition is intentional in the project. Before simulating or querying a
plant, we must decide what counts as a Conveyor, Motor, Package, or Truck.
Ontly formalizes that vocabulary in the contract. Fabric Ontology binds it to
sources, Graph makes instances navigable, and the Digital Twin adds operational
state. Queries can then refer to the same world without hiding semantics inside
a sequence of joins.

This matters because a simulation produces more than numbers: it produces
statements about a possible world. Ontology lets us declare, challenge, extend,
and reuse that world.

## Why it exists

An industrial simulation is more than an algorithm. It coordinates definitions
of the physical world, rules, identities, events, questions, and explanation
policies. Keeping them outside the portal allows the experiment to change
without recompiling the interface and shows which part produces each answer.

## PySharp: defining what happens

`Scenarios/conveyor-line/behavior.py` receives immutable context and builds a
`ScenarioFrame` through a narrow host API. The script defines speed, movement,
and power draw. The C# runtime owns the clock, RunId, publishing, and security.

`Questions/questions.py` defines each question's number, text, subject, and
identifier. The identifier selects an allow-listed C# executor, so the script
cannot introduce arbitrary KQL.

This separation can extend to anomalies, recipes, calendars, stochastic
distributions, and estimation rules. PySharp is the language of the experiment,
not the semantic data model.

## Ontly: defining what it means

`Contracts/industrial.contract.yaml` defines Conveyor, Motor, Package, and
Truck, together with Telemetry, BusinessEvent, Relationship, and Configuration
messages. Exposed primitives become domain scalars.

The repository template under `ops/config` is also a build input. The
`Ontly.Generators` NuGet analyzer compiles it into C# records and scalar value
objects on every build. `Motor`, `Conveyor`, `Package`, and `Truck` are therefore
generated types rather than handwritten records. `Ontly.Domain` and
`Ontly.CSharp` are consumed as NuGet packages, not source project references.

At startup, the Web application loads the active external contract again and
validates payloads before Event Hub. Runtime aggregates such as `TwinSnapshot`
remain handwritten because they contain execution state and dictionaries that
do not belong to the portable contract.

The Fabric adapter unwraps Ontly scalar values into the existing flat event
envelope. This boundary is intentional: generated domain types improve the
model without changing property names, order, null behavior, or JSON primitive
types already mapped in Fabric.

Ontly and PySharp cooperate while remaining distinct:

| Question | Owner |
|---|---|
| Which concepts and value objects exist? | Ontly |
| How does this experiment evolve? | PySharp |
| What was observed? | Eventhouse |
| How are objects connected? | Ontology and Graph |
| What is the contextualized operational state? | Digital Twin |
| How do I ask in natural language? | Ralf |

## Ralf: defining the conversation

`Chat/system-prompt.md` enforces three categories: observed, correlated, and
estimated. Ralf selects a supported question, the service runs the parameterized
query, and Ralf explains only the evidence trail. The model has no access to a
KQL editor and cannot turn correlation into causation.

## External folder

```text
D:\Configurations\ontlyindustrial\
  appsettings.json
  Contracts\industrial.contract.yaml
  Contracts\ontly.yaml
  Scenarios\conveyor-line\simulator.yaml
  Scenarios\conveyor-line\behavior.py
  Questions\questions.py
  Chat\system-prompt.md
  Hmi\conveyor-line\layout.yaml
  Hmi\conveyor-line\layout.csx
  Hmi\conveyor-line\assets\
```

All mutable definitions live here. The repository retains hosts, adapters,
verified queries, and the UI.
