using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using OntlyIndustrial.Domain;
using OntlyIndustrial.Fabric;
using OntlyIndustrial.Scenarios;
using OntlyIndustrial.Simulation;
using Xunit;

namespace OntlyIndustrial.Tests;

public sealed class OntlyGeneratedDomainTests
{
    private static readonly DateTimeOffset Timestamp =
        new(2026, 9, 14, 22, 37, 3, TimeSpan.Zero);

    [Fact]
    public void Domain_entities_are_generated_with_Ontly_scalar_types()
    {
        var constructor = typeof(Motor).GetConstructors(BindingFlags.Public | BindingFlags.Instance).Single();
        var parameters = constructor.GetParameters();

        Assert.Equal(
            [typeof(EntityId), typeof(EntityName), typeof(PositionMeters), typeof(PositionMeters), typeof(CurrentAmps)],
            parameters.Select(parameter => parameter.ParameterType));
        Assert.DoesNotContain("TwinModel.cs", typeof(Motor).AssemblyQualifiedName ?? string.Empty);
    }

    [Fact]
    public void Telemetry_json_is_identical_when_null_fields_are_omitted()
    {
        var publisher = CreatePublisher(includeNullFields: false);
        var payload = new FabricEventPublisher.EventEnvelope
        {
            MessageType = "Telemetry",
            SchemaVersion = "1.1",
            RunId = "run-1",
            Timestamp = Timestamp,
            EntityId = "M01",
            Metric = "current",
            Value = 13.1
        };

        Assert.Equal(
            "{\"MessageType\":\"Telemetry\",\"SchemaVersion\":\"1.1\",\"RunId\":\"run-1\",\"Timestamp\":\"2026-09-14T22:37:03+00:00\",\"EntityId\":\"M01\",\"Metric\":\"current\",\"Value\":13.1}",
            publisher.SerializePayload(payload));
    }

    [Fact]
    public void Telemetry_json_is_identical_when_null_fields_are_included()
    {
        var publisher = CreatePublisher(includeNullFields: true);
        var payload = new FabricEventPublisher.EventEnvelope
        {
            MessageType = "Telemetry",
            SchemaVersion = "1.1",
            RunId = "run-1",
            Timestamp = Timestamp,
            EntityId = "M01",
            Metric = "current",
            Value = 13.1
        };

        Assert.Equal(
            "{\"MessageType\":\"Telemetry\",\"SchemaVersion\":\"1.1\",\"RunId\":\"run-1\",\"Timestamp\":\"2026-09-14T22:37:03+00:00\",\"EntityId\":\"M01\",\"Metric\":\"current\",\"Value\":13.1,\"EventType\":null,\"SubjectId\":null,\"TargetId\":null,\"PackageId\":null,\"WeightKg\":null,\"PositionMeters\":null,\"CurrentAmps\":null,\"SpeedMetersPerSecond\":null,\"MotorId\":null,\"ConveyorId\":null,\"TruckId\":null}",
            publisher.SerializePayload(payload));
    }

    [Fact]
    public void Business_event_json_keeps_the_existing_Fabric_shape()
    {
        var publisher = CreatePublisher(includeNullFields: false);
        var payload = new FabricEventPublisher.EventEnvelope
        {
            MessageType = "BusinessEvent",
            SchemaVersion = "1.1",
            RunId = "run-1",
            Timestamp = Timestamp,
            EventType = "PackageLoaded",
            SubjectId = "P001",
            TargetId = "T01"
        };

        Assert.Equal(
            "{\"MessageType\":\"BusinessEvent\",\"SchemaVersion\":\"1.1\",\"RunId\":\"run-1\",\"Timestamp\":\"2026-09-14T22:37:03+00:00\",\"EventType\":\"PackageLoaded\",\"SubjectId\":\"P001\",\"TargetId\":\"T01\"}",
            publisher.SerializePayload(payload));
    }

    [Fact]
    public void Configuration_json_keeps_the_existing_Fabric_shape()
    {
        var publisher = CreatePublisher(includeNullFields: true);
        var package = new Package(new EntityId("P001"), new WeightKg(6), new PositionMeters(10));
        var motor = new Motor(
            new EntityId("M01"),
            new EntityName("Drive motor 01"),
            new PositionMeters(0),
            new PositionMeters(5),
            new CurrentAmps(5));
        var payload = new FabricEventPublisher.EventEnvelope
        {
            MessageType = "Configuration",
            SchemaVersion = "1.1",
            RunId = "run-1",
            Timestamp = Timestamp,
            EntityId = package.Id.Value,
            Metric = "position",
            Value = package.PositionMeters.Value,
            EventType = "PackageLoaded",
            SubjectId = package.Id.Value,
            TargetId = "T01",
            PackageId = package.Id.Value,
            WeightKg = package.WeightKg.Value,
            PositionMeters = package.PositionMeters.Value,
            CurrentAmps = motor.NominalCurrentAmps.Value,
            SpeedMetersPerSecond = 1.11,
            MotorId = motor.Id.Value,
            ConveyorId = "C01",
            TruckId = "T01"
        };

        Assert.Equal(
            "{\"MessageType\":\"Configuration\",\"SchemaVersion\":\"1.1\",\"RunId\":\"run-1\",\"Timestamp\":\"2026-09-14T22:37:03+00:00\",\"EntityId\":\"P001\",\"Metric\":\"position\",\"Value\":10,\"EventType\":\"PackageLoaded\",\"SubjectId\":\"P001\",\"TargetId\":\"T01\",\"PackageId\":\"P001\",\"WeightKg\":6,\"PositionMeters\":10,\"CurrentAmps\":5,\"SpeedMetersPerSecond\":1.11,\"MotorId\":\"M01\",\"ConveyorId\":\"C01\",\"TruckId\":\"T01\"}",
            publisher.SerializePayload(payload));
    }

    [Fact]
    public void PySharp_scenario_runs_with_the_generated_domain()
    {
        var root = FindRepositoryRoot();
        var catalog = new ScenarioCatalog(
            Path.Combine(root, "ops", "config"),
            NullLogger<ScenarioCatalog>.Instance);
        var simulator = new DeterministicSimulator(catalog.DefaultScenario, Timestamp);

        var snapshot = simulator.At(TimeSpan.Zero);

        Assert.Equal("C01", snapshot.Conveyor.Id.Value);
        Assert.Equal(4, snapshot.Packages.Count);
        Assert.Equal(6, snapshot.Packages[0].WeightKg.Value);
        Assert.Equal(2, snapshot.MotorCurrents.Count);
        Assert.All(snapshot.Telemetry, point => Assert.Equal(Timestamp, point.Timestamp));

        var layout = catalog.DefaultLayout;
        var scene = layout.Definition.Scenes.Single();
        var frame = layout.Behavior(new HmiScriptContext
        {
            Layout = layout.Definition,
            Scene = scene,
            Snapshot = snapshot,
            Visuals = scene.Visuals,
            Panels = scene.Panels
        });
        Assert.Equal(4, frame.Visuals.Count);
    }

    private static FabricEventPublisher CreatePublisher(bool includeNullFields)
    {
        var root = FindRepositoryRoot();
        var contracts = new OntlyContractCatalog(Path.Combine(root, "ops", "config"));
        return new FabricEventPublisher(
            new FabricOptions { IncludeNullFields = includeNullFields },
            contracts);
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "OntlyIndustrial.slnx")))
                return directory.FullName;
            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("OntlyIndustrial repository root not found.");
    }
}
