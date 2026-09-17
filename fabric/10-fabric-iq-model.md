# OntlyIndustrial model for Digital Twin Builder and Fabric IQ

This document is the binding specification. The simulator defines identities,
measurements, and events. Eventhouse preserves observations, while the
Lakehouse exposes typed data and context to Digital Twin Builder and Ontology.
The canonical source model is
`$(configFolder)\Scenarios\conveyor-line\simulator.yaml`.

## Entity types

| Entity type | Identity key | Master binding | Time-series binding | Main properties |
|---|---|---|---|---|
| Conveyor | `ConveyorId` | `Conveyors` | `ConveyorTelemetry` | Name, LengthMeters, NominalSpeedMetersPerSecond, SpeedMetersPerSecond |
| Motor | `MotorId` | `Motors` | `MotorTelemetry` | Name, ZoneStartMeters, ZoneEndMeters, NominalCurrentAmps, CurrentAmps |
| Package | `PackageId` | `Packages` | `PackageTelemetry` | WeightKg, PositionMeters |
| Truck | `TruckId` | `Trucks` | none | Name |

Use `Timestamp` as the time field for every series. Keep `RunId` as an
observation property to separate demo executions. `RunId` does not replace the
entity identity key.

## Relationship types

| Relationship | From | To | Lakehouse binding | Meaning |
|---|---|---|---|---|
| `drives` | Motor | Conveyor | `MotorDrivesConveyor` | static topology |
| `travelsOn` | Package | Conveyor | `PackageTravelsOnConveyor` | expected scenario path |
| `loadedOn` | Package | Truck | `PackageLoadedOnTruck` | fact derived from `PackageLoaded` |

`PackageLoadedOnTruck` is historical at
`RunId + PackageId + TruckId` grain. Graph can therefore materialize multiple
edges for the same Package-Truck pair across runs. `PackageLatestLoad` exposes
the current state per package for consumers that do not require history.

Do not model Package-to-Motor `affectedBy` as a persistent relationship. The
motor changes during a run, and `PackageMotorSamples()` calculates it from
position, zone, RunId, and timestamp.

## Fabric IQ questions

- What is the latest state of C01, M01, M02, and the four packages?
- Which packages from the latest run were loaded onto T01?
- Which package loaded onto T01 had the largest estimated current contribution, and in which motor zone was its peak observed?
- Which path connects the motor, conveyor, package, and truck?

`PeakCurrentAmps` remains an observed total signal.
`EstimatedContributionAmps` derives from the simulator's declared rule,
`WeightKg × 0.30`, and explicitly identifies the modeled part of the answer.

## Refresh

1. Wait until the five Eventhouse shortcuts are current in the Lakehouse.
2. Run `06-lakehouse-derived.sql`.
3. Refresh data in Digital Twin Builder.
4. Refresh the Ontology graph model.
5. Run `08-graph.gql` and the Fabric IQ questions.

In the verified Digital Twin Builder configuration, mappings and
contextualization flows are separate from the Ontology Graph refresh. They share
domain keys, but they are different items and do not update automatically together.
