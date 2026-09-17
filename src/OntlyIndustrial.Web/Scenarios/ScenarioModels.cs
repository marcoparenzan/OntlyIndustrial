using OntlyIndustrial.Domain;

namespace OntlyIndustrial.Scenarios;

// Defines the industrial world and the data produced by its simulator.
// It is deliberately independent from any HMI or screen coordinates.
public sealed class IndustrialScenario
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ScriptDefinition BehaviorScript { get; set; } = new() { File = "behavior.csx" };
    public ConveyorDefinition Conveyor { get; set; } = new();
    public List<MotorDefinition> Motors { get; set; } = [];
    public TruckDefinition Truck { get; set; } = new();
    public List<PackageDefinition> Packages { get; set; } = [];
    public List<RelationshipDefinition> Relationships { get; set; } = [];
}

public sealed class ConveyorDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double LengthMeters { get; set; }
    public double NominalSpeedMetersPerSecond { get; set; }
    public Conveyor ToDomain() => new(
        new EntityId(Id),
        new EntityName(Name),
        new PositionMeters(LengthMeters),
        new SpeedMetersPerSecond(NominalSpeedMetersPerSecond));
}

public sealed class MotorDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double ZoneStartMeters { get; set; }
    public double ZoneEndMeters { get; set; }
    public double NominalCurrentAmps { get; set; }
    public Motor ToDomain() => new(
        new EntityId(Id),
        new EntityName(Name),
        new PositionMeters(ZoneStartMeters),
        new PositionMeters(ZoneEndMeters),
        new CurrentAmps(NominalCurrentAmps));
}

public sealed class TruckDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Truck ToDomain() => new(new EntityId(Id), new EntityName(Name));
}

public sealed class PackageDefinition
{
    public string Id { get; set; } = string.Empty;
    public double WeightKg { get; set; }
    public double InitialPositionMeters { get; set; }
    public Package ToDomain() => new(
        new EntityId(Id),
        new WeightKg(WeightKg),
        new PositionMeters(InitialPositionMeters));
}

public sealed class RelationshipDefinition
{
    public string SubjectId { get; set; } = string.Empty;
    public string Predicate { get; set; } = string.Empty;
    public string ObjectId { get; set; } = string.Empty;
    public TwinRelationship ToDomain() => new(SubjectId, Predicate, ObjectId);
}

// Defines only presentation: switchable scenes, panels, visuals, assets and motion mappings.
public sealed class HmiLayout
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ScriptDefinition LayoutScript { get; set; } = new() { File = "layout.csx" };
    public List<HmiSceneDefinition> Scenes { get; set; } = [];
}

public sealed class HmiSceneDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AssetLabel { get; set; } = string.Empty;
    public List<HmiVisualDefinition> Visuals { get; set; } = [];
    public List<HmiPanelDefinition> Panels { get; set; } = [];
}

public sealed class HmiVisualDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Asset { get; set; } = string.Empty;
    public HmiSpriteDefinition Sprite { get; set; } = new();
    public HmiBoundaryDefinition Boundary { get; set; } = new();
    public HmiMovementDefinition? Movement { get; set; }
}

public sealed class HmiSpriteDefinition
{
    public int Column { get; set; }
    public int Row { get; set; }
    public int Columns { get; set; } = 4;
    public int Rows { get; set; } = 2;
}

public sealed class HmiBoundaryDefinition
{
    public double X { get; set; }
    public double Y { get; set; }
    public double Width { get; set; }
    public double Height { get; set; }
    public HmiAnchorDefinition Anchor { get; set; } = new();
}

public sealed class HmiAnchorDefinition
{
    // Percent of the visual boundary: 0/0 is top-left, 50/50 is center.
    public double X { get; set; }
    public double Y { get; set; }
}

public sealed class ScriptDefinition
{
    // Exactly one of File or Code should be specified in YAML.
    public string? File { get; set; }
    public string? Code { get; set; }
}

public sealed class HmiMovementDefinition
{
    public string Type { get; set; } = "fixed";
    public string Binding { get; set; } = string.Empty;
    public double InputMin { get; set; }
    public double InputMax { get; set; }
    public double XMin { get; set; }
    public double XMax { get; set; }
}

public sealed class HmiPanelDefinition
{
    public string Id { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public HmiBoundaryDefinition Boundary { get; set; } = new();
}

public sealed record ScenarioFrame(
    double ConveyorSpeed,
    IReadOnlyList<Package> Packages,
    IReadOnlyDictionary<string, double> MotorCurrents);

/// <summary>
/// Narrow host API exposed to PySharp scenario definitions. Python defines the experiment;
/// the host retains construction of domain objects and the final immutable frame.
/// </summary>
public sealed class ScenarioPythonApi
{
    public ScenarioFrameBuilder Frame(double conveyorSpeed) => new(conveyorSpeed);
    public Package Move(Package package, double positionMeters) =>
        package with { PositionMeters = new PositionMeters(positionMeters) };
}

public sealed class ScenarioFrameBuilder(double conveyorSpeed)
{
    private readonly List<Package> _packages = [];
    private readonly Dictionary<string, double> _motorCurrents = new(StringComparer.OrdinalIgnoreCase);

    public void AddPackage(Package package) => _packages.Add(package);
    public void AddMotorCurrent(string motorId, double currentAmps) => _motorCurrents[motorId] = currentAmps;
    public ScenarioFrame Build() => new(conveyorSpeed, _packages.ToArray(), new Dictionary<string, double>(_motorCurrents));
}

public sealed class ScenarioScriptContext
{
    public required IndustrialScenario Scenario { get; init; }
    public required TimeSpan Elapsed { get; init; }
    public required Conveyor Conveyor { get; init; }
    public required IReadOnlyList<Motor> Motors { get; init; }
    public required IReadOnlyList<Package> InitialPackages { get; init; }
    public required Truck Truck { get; init; }
    public required IReadOnlyList<TwinRelationship> Relationships { get; init; }
}

public sealed record HmiVisualState(double X, double Y, double? Rotation = null);
public sealed record HmiFrame(IReadOnlyDictionary<string, HmiVisualState> Visuals)
{
    public static HmiFrame Empty { get; } = new(new Dictionary<string, HmiVisualState>());
}

public sealed class HmiScriptContext
{
    public required HmiLayout Layout { get; init; }
    public required HmiSceneDefinition Scene { get; init; }
    public required TwinSnapshot Snapshot { get; init; }
    public required IReadOnlyList<HmiVisualDefinition> Visuals { get; init; }
    public required IReadOnlyList<HmiPanelDefinition> Panels { get; init; }
}

public sealed record ScenarioPackage(
    IndustrialScenario Definition,
    string DirectoryPath,
    Func<ScenarioScriptContext, ScenarioFrame> Behavior);

public sealed record HmiLayoutPackage(
    HmiLayout Definition,
    string DirectoryPath,
    Func<HmiScriptContext, HmiFrame> Behavior)
{
    public string AssetDirectory => Path.Combine(DirectoryPath, "assets");
    public string AssetUrl(string relativePath)
    {
        var normalized = relativePath.Replace('\\', '/');
        if (normalized.StartsWith("assets/", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[7..];
        return $"/hmi-assets/{Definition.Id}/{normalized}";
    }
}
