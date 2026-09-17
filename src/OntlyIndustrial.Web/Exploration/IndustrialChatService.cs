using System.Text;
using Microsoft.Extensions.AI;
using RalfAI.Providers;

namespace OntlyIndustrial.Web.Exploration;

public sealed record IndustrialChatReply(string Text, ExplorerAnswer? Evidence, string QuestionId, string ModelId);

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
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "RalfAI provider not configured; chat uses deterministic question matching.");
        }
    }

    public bool IsAiConfigured => _chat is not null;

    public async Task<IndustrialChatReply> AskAsync(
        string text,
        string runId,
        string truckId,
        CancellationToken cancellationToken = default)
    {
        var questionId = _chat is null
            ? MatchLocally(text)
            : await ClassifyAsync(text, cancellationToken);

        var evidence = await _explorer.AskAsync(questionId, runId, truckId, cancellationToken);
        if (evidence is null)
            return new("Non trovo evidenze per il run selezionato.", null, questionId, _modelId);

        var answer = _chat is null
            ? evidence.Narrative
            : await ExplainAsync(text, evidence, cancellationToken);

        return new(answer, evidence, questionId, _modelId);
    }

    private async Task<string> ClassifyAsync(string text, CancellationToken cancellationToken)
    {
        var choices = string.Join('\n', _explorer.Questions.Select(q => $"{q.Id}: {q.Prompt}"));
        var response = await _chat!.GetResponseAsync(
            $"{_systemPrompt}\n\nDomande disponibili:\n{choices}\n\nDomanda utente: {text}\n\nRispondi solo con l'id.",
            cancellationToken: cancellationToken);
        var id = response.Text.Trim().Trim('`', '"', '\'', '.', ' ');
        return _explorer.Questions.Any(q => q.Id.Equals(id, StringComparison.OrdinalIgnoreCase))
            ? id
            : MatchLocally(text);
    }

    private async Task<string> ExplainAsync(string text, ExplorerAnswer evidence, CancellationToken cancellationToken)
    {
        var facts = new StringBuilder()
            .AppendLine($"Domanda: {text}")
            .AppendLine($"RunId: {evidence.RunId}")
            .AppendLine($"Risultato: {evidence.Narrative}");
        foreach (var item in evidence.Evidence)
            facts.AppendLine($"- {item.Kind}; {item.Label}; {item.Value}; fonte={item.Source}; {item.Explanation}");

        var response = await _chat!.GetResponseAsync(
            $"{_systemPrompt}\n\nSpiega in italiano, in massimo 100 parole, usando esclusivamente queste evidenze:\n{facts}",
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

    private const string DefaultPrompt = "Sei Ralf, l'interlocutore dell'Industrial Explorer. Non inventare misure, entità, relazioni o causalità.";
}
