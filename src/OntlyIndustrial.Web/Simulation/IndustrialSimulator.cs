using OntlyIndustrial.Domain;
using OntlyIndustrial.Scenarios;

namespace OntlyIndustrial.Simulation;

public static class MotorZoneResolver
{
    public static Motor? DetermineMotor(Package package, IReadOnlyList<Motor> motors, Conveyor conveyor)
    {
        if (package.PositionMeters.Value < 0 || package.PositionMeters.Value >= conveyor.LengthMeters.Value) return null;
        return motors.FirstOrDefault(motor =>
            package.PositionMeters.Value >= motor.ZoneStartMeters.Value &&
            package.PositionMeters.Value < motor.ZoneEndMeters.Value);
    }
}

public sealed class DeterministicSimulator
{
    private readonly ScenarioPackage _package;
    private readonly DateTimeOffset _start;
    private readonly string _runId;
    private readonly Conveyor _conveyor;
    private readonly IReadOnlyList<Motor> _motors;
    private readonly IReadOnlyList<Package> _initialPackages;
    private readonly Truck _truck;
    private readonly IReadOnlyList<TwinRelationship> _relationships;

    public DeterministicSimulator(ScenarioPackage package, DateTimeOffset? start = null)
    {
        _package = package;
        _start = start ?? DateTimeOffset.UtcNow;
        _runId = _start.UtcDateTime.ToString("yyyyMMddTHHmmssfffZ");
        _conveyor = package.Definition.Conveyor.ToDomain();
        _motors = package.Definition.Motors.Select(item => item.ToDomain()).ToArray();
        _initialPackages = package.Definition.Packages.Select(item => item.ToDomain()).ToArray();
        _truck = package.Definition.Truck.ToDomain();
        _relationships = package.Definition.Relationships.Select(item => item.ToDomain()).ToArray();
    }

    public TwinSnapshot At(TimeSpan elapsed)
    {
        // The compiled C# script receives every domain object. It returns only
        // the changing frame; identity, topology and event semantics stay here.
        var frame = _package.Behavior(new ScenarioScriptContext
        {
            Scenario = _package.Definition,
            Elapsed = elapsed,
            Conveyor = _conveyor,
            Motors = _motors,
            InitialPackages = _initialPackages,
            Truck = _truck,
            Relationships = _relationships
        });

        var timestamp = _start + elapsed;
        var telemetry = new List<TelemetryPoint>
        {
            new(timestamp, _conveyor.Id.Value, "speed", frame.ConveyorSpeed)
        };
        telemetry.AddRange(frame.Packages.Select(item => new TelemetryPoint(timestamp, item.Id.Value, "position", item.PositionMeters.Value)));
        telemetry.AddRange(frame.MotorCurrents.Select(item => new TelemetryPoint(timestamp, item.Key, "current", item.Value)));

        var events = frame.Packages.SelectMany(package =>
        {
            var result = new List<BusinessEvent>();
            if (elapsed <= TimeSpan.FromSeconds(1)) result.Add(new(timestamp, "PackageEntered", package.Id.Value, _conveyor.Id.Value));
            if (package.PositionMeters.Value >= _conveyor.LengthMeters.Value) result.Add(new(timestamp, "PackageExited", package.Id.Value, _conveyor.Id.Value));
            if (package.PositionMeters.Value >= _conveyor.LengthMeters.Value) result.Add(new(timestamp, "PackageLoaded", package.Id.Value, _truck.Id.Value));
            return result;
        }).ToArray();

        return new TwinSnapshot(timestamp, _conveyor, _motors, frame.Packages, _truck,
            frame.MotorCurrents, frame.ConveyorSpeed, _relationships, telemetry, events, _runId);
    }
}
