namespace OntlyIndustrial.Domain;

public enum AssetOrientation { NE, NW, SE, SW }

public sealed record Motor(string Id, string Name, double ZoneStartMeters, double ZoneEndMeters, double NominalCurrentAmps);
public sealed record Conveyor(string Id, string Name, double LengthMeters, double NominalSpeedMetersPerSecond);
public sealed record Package(string Id, double WeightKg, double PositionMeters);
public sealed record Truck(string Id, string Name);

public sealed record TwinRelationship(string SubjectId, string Predicate, string ObjectId);
public sealed record TelemetryPoint(DateTimeOffset Timestamp, string EntityId, string Metric, double Value);
public sealed record BusinessEvent(DateTimeOffset Timestamp, string EventType, string SubjectId, string TargetId);

public sealed record TwinSnapshot(
    DateTimeOffset Timestamp,
    Conveyor Conveyor,
    IReadOnlyList<Motor> Motors,
    IReadOnlyList<Package> Packages,
    Truck Truck,
    IReadOnlyDictionary<string, double> MotorCurrents,
    double ConveyorSpeed,
    IReadOnlyList<TwinRelationship> Relationships,
    IReadOnlyList<TelemetryPoint> Telemetry,
    IReadOnlyList<BusinessEvent> BusinessEvents,
    string RunId);
