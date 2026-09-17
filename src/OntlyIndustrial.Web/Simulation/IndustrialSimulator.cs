using OntlyIndustrial.Domain;
using OntlyIndustrial.Scenarios;

namespace OntlyIndustrial.Simulation;

public static class MotorZoneResolver
{
    public static Motor? DetermineMotor(Package package, IReadOnlyList<Motor> motors, Conveyor conveyor)
    {
        if (package.PositionMeters < 0 || package.PositionMeters >= conveyor.LengthMeters) return null;
        return motors.FirstOrDefault(motor =>
            package.PositionMeters >= motor.ZoneStartMeters &&
            package.PositionMeters < motor.ZoneEndMeters);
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
            new(timestamp, _conveyor.Id, "speed", frame.ConveyorSpeed)
        };
        telemetry.AddRange(frame.Packages.Select(item => new TelemetryPoint(timestamp, item.Id, "position", item.PositionMeters)));
        telemetry.AddRange(frame.MotorCurrents.Select(item => new TelemetryPoint(timestamp, item.Key, "current", item.Value)));

        var events = frame.Packages.SelectMany(package =>
        {
            var result = new List<BusinessEvent>();
            if (elapsed <= TimeSpan.FromSeconds(1)) result.Add(new(timestamp, "PackageEntered", package.Id, _conveyor.Id));
            if (package.PositionMeters >= _conveyor.LengthMeters) result.Add(new(timestamp, "PackageExited", package.Id, _conveyor.Id));
            if (package.PositionMeters >= _conveyor.LengthMeters) result.Add(new(timestamp, "PackageLoaded", package.Id, _truck.Id));
            return result;
        }).ToArray();

        return new TwinSnapshot(timestamp, _conveyor, _motors, frame.Packages, _truck,
            frame.MotorCurrents, frame.ConveyorSpeed, _relationships, telemetry, events, _runId);
    }
}
