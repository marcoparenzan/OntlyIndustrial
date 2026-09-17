using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Data.SchemaRegistry;
using Azure.Messaging.EventHubs;
using Azure.Messaging.EventHubs.Producer;
using OntlyIndustrial.Domain;

namespace OntlyIndustrial.Fabric;

public sealed class FabricEventPublisher : IAsyncDisposable
{
    private readonly EventHubProducerClient? _client;
    private readonly SchemaRegistryClient? _schemaRegistry;
    private readonly FabricOptions _options;
    private readonly JsonSerializerOptions _jsonOptions;
    private readonly OntlyContractCatalog _contracts;
    private bool _definitionPublished;

    public FabricEventPublisher(FabricOptions options, OntlyContractCatalog contracts)
    {
        _options = options;
        _contracts = contracts;
        _jsonOptions = new JsonSerializerOptions
        {
            DefaultIgnoreCondition = options.IncludeNullFields
                ? JsonIgnoreCondition.Never
                : JsonIgnoreCondition.WhenWritingNull
        };

        if (!string.IsNullOrWhiteSpace(options.EventHubsConnectionString) &&
            !string.IsNullOrWhiteSpace(options.EventHubName))
            _client = new EventHubProducerClient(options.EventHubsConnectionString, options.EventHubName);

        if (!string.IsNullOrWhiteSpace(options.EventHubsConnectionString))
            _schemaRegistry = new SchemaRegistryClient(
                GetSchemaRegistryEndpoint(options).Host,
                FabricCredentialFactory.Create(options));
    }

    public bool IsConfigured => _client is not null;
    public bool IsSchemaRegistryConfigured => _schemaRegistry is not null;

    public async Task PublishSchemaDefinitionAsync(CancellationToken cancellationToken = default)
    {
        if (_schemaRegistry is null || _definitionPublished) return;

        await _schemaRegistry.RegisterSchemaAsync(
            _options.SchemaRegistryGroup,
            _options.SchemaRegistryName,
            EventSchema,
            SchemaFormat.Json,
            cancellationToken: cancellationToken);
        _definitionPublished = true;
    }

    public async Task PublishConfigurationMessageAsync(
        TwinSnapshot snapshot,
        CancellationToken cancellationToken = default)
    {
        if (_client is null)
            throw new InvalidOperationException("Event Hubs non configurato.");

        var package = snapshot.Packages.FirstOrDefault();
        var motor = snapshot.Motors.FirstOrDefault();
        var businessEvent = snapshot.BusinessEvents.FirstOrDefault();
        var payload = new EventEnvelope
        {
            MessageType = "Configuration",
            SchemaVersion = "1.1",
            RunId = snapshot.RunId,
            Timestamp = snapshot.Timestamp,
            EntityId = package?.Id.Value ?? snapshot.Conveyor.Id.Value,
            Metric = "position",
            Value = package?.PositionMeters.Value ?? 0,
            EventType = businessEvent?.EventType ?? "PackageLoaded",
            SubjectId = businessEvent?.SubjectId ?? package?.Id.Value ?? "P001",
            TargetId = businessEvent?.TargetId ?? snapshot.Truck.Id.Value,
            PackageId = package?.Id.Value ?? "P001",
            WeightKg = package?.WeightKg.Value ?? 0,
            PositionMeters = package?.PositionMeters.Value ?? 0,
            CurrentAmps = motor is null ? 0 : snapshot.MotorCurrents.GetValueOrDefault(motor.Id.Value),
            SpeedMetersPerSecond = snapshot.ConveyorSpeed,
            MotorId = motor?.Id.Value ?? "M01",
            ConveyorId = snapshot.Conveyor.Id.Value,
            TruckId = snapshot.Truck.Id.Value
        };

        await _client.SendAsync([CreateEventData(payload, "Configuration", snapshot.RunId, "ConfigurationMessage")], cancellationToken);
    }

    public async Task PublishAsync(TwinSnapshot snapshot, CancellationToken cancellationToken = default)
    {
        if (_client is null) return;

        using var batch = await _client.CreateBatchAsync(cancellationToken);
        foreach (var point in snapshot.Telemetry)
            batch.TryAdd(CreateEventData(new EventEnvelope
            {
                MessageType = "Telemetry",
                SchemaVersion = "1.1",
                RunId = snapshot.RunId,
                Timestamp = point.Timestamp,
                EntityId = point.EntityId,
                Metric = point.Metric,
                Value = point.Value
            }, "Telemetry", snapshot.RunId, "TelemetryMessage"));

        foreach (var item in snapshot.BusinessEvents)
            batch.TryAdd(CreateEventData(new EventEnvelope
            {
                MessageType = "BusinessEvent",
                SchemaVersion = "1.1",
                RunId = snapshot.RunId,
                Timestamp = item.Timestamp,
                EventType = item.EventType,
                SubjectId = item.SubjectId,
                TargetId = item.TargetId
            }, "BusinessEvent", snapshot.RunId, "BusinessEventMessage"));

        await _client.SendAsync(batch, cancellationToken);
    }

    private EventData CreateEventData(EventEnvelope payload, string messageType, string runId, string contractType)
    {
        _contracts.ValidatePayload(contractType, payload);
        var eventData = new EventData(SerializePayload(payload))
        {
            ContentType = "application/json"
        };
        eventData.Properties["MessageType"] = messageType;
        eventData.Properties["RunId"] = runId;
        return eventData;
    }

    internal string SerializePayload(EventEnvelope payload) =>
        JsonSerializer.Serialize(payload, _jsonOptions);

    public async ValueTask DisposeAsync()
    {
        if (_client is not null) await _client.DisposeAsync();
    }

    private static Uri GetSchemaRegistryEndpoint(FabricOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.SchemaRegistryEndpoint))
            return new Uri(options.SchemaRegistryEndpoint, UriKind.Absolute);

        var properties = EventHubsConnectionStringProperties.Parse(options.EventHubsConnectionString);
        return new UriBuilder(Uri.UriSchemeHttps, properties.Endpoint.Host).Uri;
    }

    internal sealed class EventEnvelope
    {
        public required string MessageType { get; init; }
        public string? SchemaVersion { get; init; }
        public required string RunId { get; init; }
        public required DateTimeOffset Timestamp { get; init; }
        public string? EntityId { get; init; }
        public string? Metric { get; init; }
        public double? Value { get; init; }
        public string? EventType { get; init; }
        public string? SubjectId { get; init; }
        public string? TargetId { get; init; }
        public string? PackageId { get; init; }
        public double? WeightKg { get; init; }
        public double? PositionMeters { get; init; }
        public double? CurrentAmps { get; init; }
        public double? SpeedMetersPerSecond { get; init; }
        public string? MotorId { get; init; }
        public string? ConveyorId { get; init; }
        public string? TruckId { get; init; }
    }

    private const string EventSchema = """
    {
      "$schema": "http://json-schema.org/draft-07/schema#",
      "title": "OntlyIndustrialEvent",
      "type": "object",
      "properties": {
        "MessageType": { "type": "string", "enum": ["Configuration", "Telemetry", "BusinessEvent"] },
        "SchemaVersion": { "type": ["string", "null"] },
        "RunId": { "type": "string" },
        "Timestamp": { "type": "string", "format": "date-time" },
        "EntityId": { "type": ["string", "null"] },
        "Metric": { "type": ["string", "null"] },
        "Value": { "type": ["number", "null"] },
        "EventType": { "type": ["string", "null"] },
        "SubjectId": { "type": ["string", "null"] },
        "TargetId": { "type": ["string", "null"] },
        "PackageId": { "type": ["string", "null"] },
        "WeightKg": { "type": ["number", "null"] },
        "PositionMeters": { "type": ["number", "null"] },
        "CurrentAmps": { "type": ["number", "null"] },
        "SpeedMetersPerSecond": { "type": ["number", "null"] },
        "MotorId": { "type": ["string", "null"] },
        "ConveyorId": { "type": ["string", "null"] },
        "TruckId": { "type": ["string", "null"] }
      },
      "required": ["MessageType", "RunId", "Timestamp"]
    }
    """;
}
