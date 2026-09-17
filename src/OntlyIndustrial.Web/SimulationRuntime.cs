using OntlyIndustrial.Domain;
using OntlyIndustrial.Fabric;
using OntlyIndustrial.Simulation;
using OntlyIndustrial.Scenarios;

namespace OntlyIndustrial.Web;

public sealed class SimulationRuntime(
    FabricEventPublisher publisher,
    ScenarioCatalog catalog,
    ILogger<SimulationRuntime> logger) : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(900);
    private readonly object _gate = new();
    private readonly HashSet<string> _publishedBusinessEvents = [];
    private readonly Dictionary<string, BusinessEvent> _pendingBusinessEvents = [];
    private ScenarioPackage _scenario = catalog.DefaultScenario;
    private DeterministicSimulator _simulator = new(catalog.DefaultScenario, DateTimeOffset.UtcNow);
    private DateTimeOffset _startedAt;
    private TwinSnapshot _snapshot = new DeterministicSimulator(catalog.DefaultScenario, DateTimeOffset.UtcNow).At(TimeSpan.Zero);

    public event Action? Changed;

    public bool IsRunning { get; private set; }
    public string? LastError { get; private set; }
    public ScenarioPackage Scenario => _scenario;
    public IReadOnlyCollection<ScenarioPackage> Scenarios => catalog.Scenarios;

    public TwinSnapshot Snapshot
    {
        get
        {
            lock (_gate)
                return _snapshot;
        }
    }

    public void Start()
    {
        lock (_gate)
        {
            if (IsRunning)
                return;

            _startedAt = DateTimeOffset.UtcNow;
            _simulator = new DeterministicSimulator(_scenario, _startedAt);
            _snapshot = _simulator.At(TimeSpan.Zero);
            _publishedBusinessEvents.Clear();
            _pendingBusinessEvents.Clear();
            foreach (var item in _snapshot.BusinessEvents)
                _pendingBusinessEvents[EventKey(item)] = item;
            LastError = null;
            IsRunning = true;
        }

        Changed?.Invoke();
    }

    public void Stop()
    {
        lock (_gate)
            IsRunning = false;

        Changed?.Invoke();
    }

    public void SelectScenario(string scenarioId)
    {
        lock (_gate)
        {
            _scenario = catalog.GetScenario(scenarioId);
            _startedAt = DateTimeOffset.UtcNow;
            _simulator = new DeterministicSimulator(_scenario, _startedAt);
            _snapshot = _simulator.At(TimeSpan.Zero);
            _publishedBusinessEvents.Clear();
            _pendingBusinessEvents.Clear();
            IsRunning = false;
            LastError = null;
        }
        Changed?.Invoke();
    }

    public async Task SendCurrentSnapshotAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = Snapshot;
        await publisher.PublishAsync(snapshot, cancellationToken);

        lock (_gate)
        {
            foreach (var item in snapshot.BusinessEvents)
            {
                var key = EventKey(item);
                _publishedBusinessEvents.Add(key);
                _pendingBusinessEvents.Remove(key);
            }
        }
    }

    public async Task SendConfigurationMessageAsync(CancellationToken cancellationToken = default)
    {
        await publisher.PublishConfigurationMessageAsync(Snapshot, cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TickInterval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            TwinSnapshot? snapshot = null;

            lock (_gate)
            {
                if (IsRunning)
                {
                    var current = _simulator.At(DateTimeOffset.UtcNow - _startedAt);
                    foreach (var item in current.BusinessEvents)
                    {
                        var key = EventKey(item);
                        if (!_publishedBusinessEvents.Contains(key))
                            _pendingBusinessEvents.TryAdd(key, item);
                    }

                    _snapshot = current with { BusinessEvents = _pendingBusinessEvents.Values.ToArray() };
                    snapshot = _snapshot;
                }
            }

            if (snapshot is null)
                continue;

            try
            {
                await publisher.PublishAsync(snapshot, stoppingToken);
                LastError = null;

                lock (_gate)
                {
                    foreach (var item in snapshot.BusinessEvents)
                        _publishedBusinessEvents.Add(EventKey(item));
                    _pendingBusinessEvents.Clear();

                    if (snapshot.Packages.All(package =>
                            package.PositionMeters.Value >= snapshot.Conveyor.LengthMeters.Value))
                        IsRunning = false;
                }
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                logger.LogError(exception, "Invio del tick di simulazione a Event Hubs non riuscito.");
            }

            Changed?.Invoke();
        }
    }

    private static string EventKey(BusinessEvent item) =>
        $"{item.EventType}|{item.SubjectId}|{item.TargetId}";
}
