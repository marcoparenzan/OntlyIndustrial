# Next steps

## Current state

The end-to-end proof is complete: a new simulation, typed tables, Lakehouse
derivations, Digital Twin Builder recalculation, and Graph refresh. The final
query identified `P004` as the package with the largest estimated contribution:
`5.4 A` in the `M02` zone, where the observed total peak was `13.1 A`.

Repeated `loadedOn` rows in Graph are consistent with run history.
`PackageLoadedOnTruck` keeps one row per `RunId + PackageId + TruckId`; KQL
filters `RunId` explicitly whenever a single run is required.

## Implemented evolution

### 1. Question-oriented read-only API

The application exposes stable operations rather than arbitrary KQL or GQL:

- `GET /api/runs/{runId}/impact?truckId=T01`
- `GET /api/assets/package/{packageId}`
- `GET /api/assets/package/{packageId}/relationships`

Every answer should include its source, `RunId`, timestamp, unit of measure,
and the distinction between observed, correlated, and estimated values.

### 2. Blazor portal

`/explore` reuses the HMI visual language as a Run Explorer:

- run selection
- Conveyor, Motor, Package, and Truck inspector
- time charts filtered by `RunId`
- topology separated from historical events
- an explanation of the answer's evidence chain

### 3. Ralf chat with controlled tools

`/chat` uses `RalfAI.Providers` as an open, evidence-grounded interface. For the
selected run, the application executes all questions declared in
`Questions/questions.py` that have a verified C# executor. Ralf receives the
original prompt and all returned evidence sets, then combines only the facts
needed for the answer. It does not generate free-form joins or client queries,
and it states when the evidence is insufficient. Without an AI provider, it uses
a deterministic single-question fallback.

### 4. External definitions

Physical behavior is defined in `behavior.py` and executed by PySharp. The
question catalog is Python, and Ontly defines and generates the core domain.
`Ontly.Domain`, `Ontly.CSharp`, and `Ontly.Generators` are consumed from the
local NuGet feed. Next steps:

- migrate the HMI mapping from C# Script to PySharp
- evaluate generated message DTOs only behind exact Fabric wire-compatibility tests
- add executors for timelines, assets, and run comparison
- add Microsoft Entra authentication and conversation auditing
