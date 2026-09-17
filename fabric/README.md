# OntlyIndustrial Fabric scripts

This folder follows one executable path. Earlier monolithic files and duplicate
JSON master-data and relationship files were removed. The canonical simulator
configuration is `$(configFolder)\Scenarios\conveyor-line\simulator.yaml`.

| Order | File | Environment | Result |
|---:|---|---|---|
| 0 | `00-preflight.kql` | KQL database | non-destructive inventory |
| 1 | `01-eventhouse.kql` | KQL database | raw tables, typed tables, mappings, update policies, and OneLake availability |
| 2 | `02-functions.kql` | KQL database | reusable stored functions |
| 3 | `03-diagnostics.kql` | KQL database | contract and latest-run verification |
| 4 | `04-demo.kql` | KQL database | analytical demo sequence |
| 5 | `05-lakehouse-master.sql` | Spark SQL notebook | static entities and topology |
| 6 | `06-lakehouse-derived.sql` | scheduled Spark SQL notebook | incremental lifecycle, historical loadedOn, and latest-load MERGE |
| 7 | `07-sql-endpoint.sql` | SQL analytics endpoint | consumption views |
| 8 | `08-graph.gql` | Fabric Graph | semantic navigation queries |
| 9 | `09-eventstream-contract.json` | Eventstream reference | routing and contract 1.1 |
| 10 | `10-fabric-iq-model.md` | Digital Twin Builder / Ontology | binding specification |

`01-eventhouse.kql` and `02-functions.kql` are wrapped in `.execute database
script`. Select the complete file and choose **Run** once. Run commands from
`00-preflight.kql` individually.

## Canonical objects

Raw Eventhouse tables: `Telemetry`, `BusinessEvents`, `ConfigurationMessages`.

Typed Eventhouse tables and Lakehouse shortcuts: `MotorTelemetry`,
`ConveyorTelemetry`, `PackageTelemetry`, `PackageConveyorEvents`,
`PackageTruckEvents`.

Lakehouse master tables: `Conveyors`, `Motors`, `Packages`, `Trucks`,
`MotorDrivesConveyor`, `PackageTravelsOnConveyor`.

Derived Lakehouse tables: `PackageLoadedOnTruck`, `PackageJourney`,
`PackageLatestLoad`.

The three derived tables are materialized. Shortcuts refresh without copies,
but they do not rerun SQL. Schedule the notebook containing script 06 or run it
after each simulation and before semantic refreshes.

`PackageLoadedOnTruck` preserves history at
`RunId + PackageId + TruckId` grain. `PackageLatestLoad` keeps one current row
per package. The historical Graph can therefore contain one Package-Truck edge
for each run.

## Reading the sequence

- One-time setup: `00`, `01`, `02`, `05`, `07`, `09`, `10`.
- After every run: `03`, notebook `06`, Digital Twin Builder flow, and Graph refresh without overlapping jobs.
- Observation and demo: `04` for KQL and `08` for GQL.

## Legacy artifacts

The KQL `Events` table, inline queries limited to P001/P002, and physical
Lakehouse tables occupying the name of any of the five shortcuts are outside
the current model. Never delete workspace data blindly. Rename or retain legacy
objects until the new run passes `03-diagnostics.kql`.

Use `../demo.md` for the current runbook. `../next.md` describes application evolution.
