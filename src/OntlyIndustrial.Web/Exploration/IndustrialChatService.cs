using System.Text;
using Microsoft.Extensions.AI;
using RalfAI.Providers;

namespace OntlyIndustrial.Web.Exploration;

public sealed record IndustrialChatReply(
    string Text,
    IReadOnlyList<ExplorerAnswer> Evidence,
    string Mode,
    string ModelId);

public sealed class IndustrialChatService
{
    private readonly IIndustrialExplorerService _explorer;
    private readonly IChatClient? _chat;
    private readonly string _modelId = "not-configured";
    private readonly string _systemPrompt;

    public IndustrialChatService(
        IConfiguration configuration,
        IIndustrialExplorerService explorer,
        string configurationRoot,
        ILogger<IndustrialChatService> logger)
    {
        _explorer = explorer;
        var promptPath = Path.Combine(configurationRoot, "Chat", "system-prompt.md");
        _systemPrompt = File.Exists(promptPath) ? File.ReadAllText(promptPath) : DefaultPrompt;

        try
        {
            (_chat, _modelId) = ChatClientFactory.Create(configuration, "industrial");
            ConfigurationStatus = $"Ralf is connected through model '{_modelId}'.";
        }
        catch (Exception exception)
        {
            ConfigurationStatus = GetConfigurationStatus(exception);
            logger.LogWarning(exception, "RalfAI provider is unavailable: {ConfigurationStatus} The chat uses deterministic question matching.", ConfigurationStatus);
        }
    }

    public bool IsAiConfigured => _chat is not null;
    public string ConfigurationStatus { get; } = "Ralf provider initialization has not completed.";

    public async Task<IndustrialChatReply> AskAsync(
        string text,
        string runId,
        string truckId,
        CancellationToken cancellationToken = default)
    {
        if (_chat is null)
            return await AskWithDeterministicFallbackAsync(text, runId, truckId, cancellationToken);

        var evidence = await GatherEvidenceAsync(runId, truckId, cancellationToken);
        if (evidence.Count == 0)
            return new("Non trovo evidenze per il run selezionato.", evidence, "open-grounded", _modelId);

        var answer = await AnswerOpenQuestionAsync(text, runId, truckId, evidence, cancellationToken);
        return new(answer, evidence, "open-grounded", _modelId);
    }

    private async Task<IndustrialChatReply> AskWithDeterministicFallbackAsync(
        string text,
        string runId,
        string truckId,
        CancellationToken cancellationToken)
    {
        var questionId = MatchLocally(text);
        var evidence = await _explorer.AskAsync(questionId, runId, truckId, cancellationToken);
        return evidence is null
            ? new("Non trovo evidenze per il run selezionato.", [], $"fallback:{questionId}", _modelId)
            : new(evidence.Narrative, [evidence], $"fallback:{questionId}", _modelId);
    }

    private async Task<IReadOnlyList<ExplorerAnswer>> GatherEvidenceAsync(
        string runId,
        string truckId,
        CancellationToken cancellationToken)
    {
        var requests = _explorer.Questions.Select(question =>
            _explorer.AskAsync(question.Id, runId, truckId, cancellationToken));
        var results = await Task.WhenAll(requests);
        return results.OfType<ExplorerAnswer>().ToArray();
    }

    private async Task<string> AnswerOpenQuestionAsync(
        string text,
        string runId,
        string truckId,
        IReadOnlyList<ExplorerAnswer> evidence,
        CancellationToken cancellationToken)
    {
        var facts = new StringBuilder()
            .AppendLine("Answer the user's exact question. Do not classify it into a predefined question.")
            .AppendLine("Combine any relevant evidence sets below. Use no facts outside this evidence.")
            .AppendLine("If the evidence cannot answer the question, say what evidence is missing instead of answering a nearby question.")
            .AppendLine("Reply in Italian in at most 140 words.")
            .AppendLine()
            .AppendLine($"User question: {text}")
            .AppendLine($"Selected RunId: {runId}")
            .AppendLine($"Selected truck: {truckId}");

        foreach (var answer in evidence)
        {
            facts.AppendLine()
                .AppendLine($"EVIDENCE SET [{answer.QuestionId}]")
                .AppendLine($"Verified result: {answer.Narrative}")
                .AppendLine($"Subject: {answer.SubjectType} {answer.SubjectId}")
                .AppendLine($"Entity path: {string.Join(" -> ", answer.EntityPath)}")
                .AppendLine($"Source: {answer.Source}");

            foreach (var metric in answer.Metrics)
                facts.AppendLine($"Metric: {metric.Label}={metric.Value}; note={metric.Note}");
            foreach (var item in answer.Evidence)
                facts.AppendLine($"Fact: kind={item.Kind}; label={item.Label}; value={item.Value}; source={item.Source}; explanation={item.Explanation}");
        }

        var response = await _chat!.GetResponseAsync(
            $"{_systemPrompt}\n\n{facts}",
            cancellationToken: cancellationToken);
        return response.Text.Trim();
    }

    private string MatchLocally(string text)
    {
        var normalized = text.ToLowerInvariant();
        if (normalized.Contains("camion") || normalized.Contains("truck") || normalized.Contains("caricat")) return "truck-load";
        if (normalized.Contains("motore") || normalized.Contains("motor") || normalized.Contains("picco")) return "motor-peak";
        return "package-impact";
    }

    private static string GetConfigurationStatus(Exception exception) => exception.Message switch
    {
        "AzureAIFoundry:Endpoint missing" => "AzureAIFoundry:Endpoint is missing.",
        "AzureAIFoundry:ApiKey missing" => "AzureAIFoundry:ApiKey is missing.",
        "OpenAI:ApiKey missing" => "OpenAI:ApiKey is missing.",
        "Anthropic:ApiKey missing" => "Anthropic:ApiKey is missing.",
        _ => "The configured AI provider could not be initialized. See the server log for details."
    };

    private const string DefaultPrompt = "You are Ralf, the Industrial Explorer conversational interface. Answer open questions only from supplied evidence. Never invent measurements, entities, relationships, or causality.";
}
