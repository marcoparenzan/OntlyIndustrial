# Industrial scenarios and HMI layouts

## Structure

```text
$(configFolder)\
  appsettings.json
  Scenarios/<scenario-id>/
    simulator.yaml
    behavior.py
  Hmi/<layout-id>/
    layout.yaml
    layout.csx
    assets/images/<image>
```

`IndustrialScenario` and `HmiLayout` are separate objects. The former produces
a `TwinSnapshot`; the latter decides how to display it. The Web application
currently loads and runs both in the same process.

The root `appsettings.json` contains Fabric configuration. It is not an HMI
asset and the server does not expose it over HTTP.

## Simulator YAML

`simulator.yaml` defines the conveyor, motors, truck, packages, and relationships.
Graphics coordinates do not belong in this file. `behaviorScript` identifies
the PySharp script executed by the embedded engine without a CPython runtime.

A script can live in a file relative to its package:

```yaml
behaviorScript:
  file: behavior.py
```

Simulation behavior intentionally lives in a file so the definition remains
visible, versionable, and separate from the portal. `layoutScript` retains the
`file` and `code` forms and currently uses C# Script.

The script context exposes:

- `Scenario` and `Elapsed`
- `Conveyor`, `Motors`, `InitialPackages`, and `Truck`
- `Relationships`

The script assigns to `result` a `ScenarioFrame` built through the `simulation`
host object. This limits interoperability to supported operations:

```python
frame = simulation.Frame(speed)
frame.AddPackage(simulation.Move(package, position))
frame.AddMotorCurrent(motor.Id, current_amps)
result = frame.Build()
```

## HMI layout YAML

`layout.yaml` contains one or more `scenes`. The dashboard selector reads this
list directly. Each scene contains `visuals` and `panels`.

Each visual has a `boundary`. `x` and `y` identify the anchor point as a
percentage of the scene. `width` and `height` specify the visual footprint,
also as scene percentages. The anchor uses percentages of the visual itself:
`{ x: 0, y: 0 }` is the top-left corner and `{ x: 50, y: 50 }` is the center.

```yaml
sprite: { column: 2, row: 0, columns: 4, rows: 2 }
boundary:
  x: 8
  y: 51
  width: 7.2
  height: 14
  anchor: { x: 0, y: 0 }
```

`sprite` describes the atlas cell and does not contain layout coordinates. The
Web application emits these values as CSS variables visible in developer tools,
so coordinates can be refined by editing YAML only.

The `packages` visual uses linear movement:

```yaml
movement:
  type: linear
  binding: positionMeters
  inputMin: 0
  inputMax: 10
  xMin: 8
  xMax: 67
```

`layout.csx` receives `Layout`, `Scene`, `Snapshot`, `Visuals`, and `Panels`.
It returns an `HmiFrame` with dynamic coordinates indexed by visual or entity ID.

## New HMI

1. Copy `$(configFolder)\Hmi\conveyor-line` under a new ID.
2. Change the `id`, name, and scenes in `layout.yaml`.
3. Add assets under `assets/images` and reference them with relative paths.
4. Adjust `boundary` (`x`, `y`, `width`, `height`, `anchor`) in YAML.
5. Change `layout.csx` only when declarative mapping is insufficient.

The server publishes only the `assets` folder; YAML and scripts stay server-side.
If a script fails to compile, the catalog logs the error and uses the fallback
behavior defined for that object.

## New question

Question descriptions live in `Questions/questions.py`. Add a dictionary with
`id`, `number`, `prompt`, and `subject`. The `id` must match an allow-listed C#
executor. Defining text does not grant access to arbitrary KQL.

## New message or entity

Update both `ops/config/Contracts/industrial.contract.yaml` and the active
external `Contracts/industrial.contract.yaml`, declaring domain scalars before
the type. Rebuild the solution so `Ontly.Generators` regenerates the CLR domain,
then restart the application. At runtime, Ontly validates the active contract
and the publisher rejects payloads missing attributes required by the declared
type. A contract shape change without a rebuild is unsupported.
