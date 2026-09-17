# Microsoft Fabric setup

## Items

Create these items in the `OntlyIndustrial` workspace:

| Type | Name |
|---|---|
| Eventhouse | `OntlyIndustrialEventhouse` |
| KQL database | `OntlyIndustrial` |
| Eventstream | `OntlyIndustrialStream` |
| Lakehouse | `OntlyIndustrialLakehouse` |
| Digital Twin Builder | Workspace-selected name; verified managed endpoint: `OntlyConveyordtdm` |
| Ontology | `OntlyConveyor` in the verified proof |
| Graph | Managed child item of the Ontology |

## Migration

Before changing existing items, run `fabric/00-preflight.kql` and preserve the
inventory. The new model does not use the `Events` table, inline queries limited
to P001/P002, or separate JSON payloads for master data and relationships.

Do not immediately delete legacy workspace items. Rename or disconnect them,
apply the new path, and remove them only after a complete run with clean diagnostics.

## Sequence

### 1. Eventhouse

1. Open the `OntlyIndustrial` KQL database.
2. Run `fabric/01-eventhouse.kql` in blocks.
3. Run `fabric/02-functions.kql`.
4. Verify raw tables, typed tables, and stored functions in Explorer.

Update policies process new extents ingested after activation. Configure them
before starting the run used in the demo.

### 2. Eventstream

1. Add Azure Event Hubs as a source.
2. Use `fabric/09-eventstream-contract.json` as a reference.
3. Create three filters on `MessageType`.
4. Connect each branch to the matching KQL table declared in the contract.
5. Use JSON and the correct mapping: `TelemetryJsonMapping`, `BusinessEventsJsonMapping`, or `ConfigurationMessagesJsonMapping`.
6. Publish Eventstream.

The SAS connection string authenticates the producer with Event Hubs. Schema
Registry uses Microsoft Entra ID. For a service principal, configure TenantId,
ClientId, and ClientSecret outside the repository and assign the required data
role on the namespace.

The demo reads endpoints, names, and credentials from the `Fabric` block in
`$(configFolder)\appsettings.json`. Restart the Web application after a change;
the publisher is created once at startup.

### 3. Producer verification

1. Start the Web application.
2. In `CONFIGURATION`, register the schema and send the configuration message.
3. Verify `ConfigurationMessages` with the first block of `03-diagnostics.kql`.
4. Switch to `DIGITAL TWIN` and run a complete simulation.
5. Run the remaining diagnostic blocks.

### 4. OneLake and Lakehouse

`01-eventhouse.kql` enables OneLake availability on five typed tables. Create
Lakehouse shortcuts with matching names: `MotorTelemetry`, `ConveyorTelemetry`,
`PackageTelemetry`, `PackageConveyorEvents`, and `PackageTruckEvents`.

If an older physical table already uses one of these names, rename it before
creating the shortcut.

Run `05-lakehouse-master.sql` in a Spark SQL notebook. Wait until the shortcuts
show the latest run, then run `06-lakehouse-derived.sql`. The script uses
`MERGE`, so it can be rerun without duplicating RunIds or packages. For automatic
updates, save it in a notebook and schedule it; shortcuts alone do not trigger
transformations. Run `07-sql-endpoint.sql` once in the SQL analytics endpoint.

### 5. Digital Twin Builder and Ontology

Apply the matrix in `fabric/10-fabric-iq-model.md`. Use domain IDs as identity
keys and `Timestamp` as the time axis. Keep `RunId` as an observation property.

After each demo run, wait for shortcut synchronization, rebuild the derived
tables, refresh Digital Twin Builder, and refresh the Ontology graph model.

### 6. Graph and final question

Run the blocks in `08-graph.gql` to show persistent paths. Then run
`04-demo.kql` for the temporal Package-to-Motor correlation.

## Definition of done

- `03-diagnostics.kql` returns no violations or duplicates for the latest RunId.
- All five typed tables contain the latest RunId.
- All five shortcuts are queryable in the Lakehouse.
- `PackageLoadedOnTruck` contains four rows per complete run; history grows with each run.
- `PackageLatestLoad` contains one current row per package.
- Digital Twin Builder displays speed, current, and position.
- Graph displays `Motor -> Conveyor <- Package -> Truck`.
- The final query returns package, weight, motor, and observed peak.
