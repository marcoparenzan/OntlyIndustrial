# Event contract 1.1

Ontly declares domain scalars, entities, and DTOs in
`Contracts/industrial.contract.yaml`. The sanitized copy under `ops/config` is
compiled at build time by the `Ontly.Generators` analyzer. The active external
copy is loaded again at startup so the application can validate each payload
against `TelemetryMessage`, `BusinessEventMessage`, or `ConfigurationMessage`
before creating `EventData`.

Every record contains `MessageType`, `RunId`, and `Timestamp`. `RunId` identifies
a simulator run and allows repeated demos without mixing their results.

The producer uses one envelope for all three message types. With
`Fabric:IncludeNullFields=true`, every contract property is serialized and
non-applicable values become `null`. Set it to `false` and restart the
application to omit null properties. The option lives in the `Fabric` block of
`$(configFolder)\appsettings.json`.

The JSON envelope remains deliberately flat to preserve Eventstream mappings
and update policies. Generated scalar value objects are unwrapped by the Fabric
adapter before serialization. Ontly governs the boundary domain while the
transport shape stays optimized for ingestion and compatibility. Regression
tests verify exact JSON strings for both null-field modes and the complete
configuration record.

## Telemetry

```json
{
  "MessageType": "Telemetry",
  "RunId": "20260913T120000123Z",
  "Timestamp": "2026-09-13T12:00:01Z",
  "EntityId": "M01",
  "Metric": "current",
  "Value": 8.6
}
```

| Metric | Allowed EntityIds | Unit | Typed table |
|---|---|---|---|
| `current` | M01, M02 | amperes | `MotorTelemetry` |
| `speed` | C01 | meters/second | `ConveyorTelemetry` |
| `position` | P001-P004 | meters | `PackageTelemetry` |

Eventstream stores the narrow record in `Telemetry`. Update policies project
specific names such as `MotorId` and `CurrentAmps`.

## BusinessEvent

```json
{
  "MessageType": "BusinessEvent",
  "RunId": "20260913T120000123Z",
  "Timestamp": "2026-09-13T12:00:08Z",
  "EventType": "PackageLoaded",
  "SubjectId": "P002",
  "TargetId": "T01"
}
```

| EventType | SubjectId | TargetId | Meaning |
|---|---|---|---|
| `PackageEntered` | PackageId | C01 | package present on C01 at run start |
| `PackageExited` | PackageId | C01 | package reached 10 m |
| `PackageLoaded` | PackageId | T01 | package loaded onto the truck |

The Web application publishes one occurrence of each transition per package
and run. The typed tables are `PackageConveyorEvents` and `PackageTruckEvents`.

## Configuration

`SEND CONFIGURATION MESSAGE` sends a record with all fields populated. It uses
`MessageType=Configuration`, `SchemaVersion=1.1`, and routes to
`ConfigurationMessages`.

This message verifies schema, types, and routing. It does not feed time series
or create operational relationships.

## Correlation rules

1. `RunId` limits correlation to one run.
2. `Timestamp` joins package position and motor current in the same tick.
3. Position selects M01 in [0,5 m) or M02 in [5,10 m).
4. `PackageLoaded` connects the package to T01.
5. `WeightKg` enriches the answer from master data.

`PeakCurrentAmps` is the total current observed in the zone.
`EstimatedContributionAmps` applies the simulator's declared physical rule,
`WeightKg × 0.30`. The demo keeps observed data distinct from modeled values.
