namespace OntlyIndustrial.Web.Exploration;

public sealed record ExplorerRun(
    string RunId,
    DateTimeOffset LastSeen,
    long Samples,
    bool IsPreview = false);

public sealed record PackageImpactAnswer(
    string RunId,
    string TruckId,
    string PackageId,
    double WeightKg,
    double EstimatedContributionAmps,
    string MotorId,
    double PeakCurrentAmps,
    double PositionAtPeakMeters,
    DateTimeOffset? PeakAt,
    DateTimeOffset? LoadedAt,
    string Source,
    bool IsPreview = false);

public sealed record ExplorerEvidence(
    string Label,
    string Value,
    string Kind,
    string Source,
    string Explanation);

public sealed record ExplorerQuestion(
    string Id,
    string Number,
    string Prompt,
    string SubjectLabel);

public sealed record ExplorerMetric(
    string Label,
    string Value,
    string Note);

public sealed record ExplorerAnswer(
    string QuestionId,
    string RunId,
    string SubjectType,
    string SubjectId,
    string Narrative,
    IReadOnlyList<ExplorerMetric> Metrics,
    IReadOnlyList<ExplorerEvidence> Evidence,
    IReadOnlyList<string> EntityPath,
    string Source,
    DateTimeOffset? ObservedAt = null,
    bool IsPreview = false);

public interface IIndustrialExplorerService
{
    bool IsFabricConfigured { get; }
    IReadOnlyList<ExplorerQuestion> Questions { get; }
    Task<IReadOnlyList<ExplorerRun>> GetRunsAsync(CancellationToken cancellationToken = default);
    Task<ExplorerAnswer?> AskAsync(
        string questionId,
        string runId,
        string truckId,
        CancellationToken cancellationToken = default);
    Task<PackageImpactAnswer?> GetPackageImpactAsync(
        string runId,
        string truckId,
        CancellationToken cancellationToken = default);
}
