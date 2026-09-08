namespace QueryPilot.Application.Interfaces;

/// <summary>
/// Abstraction over whatever LLM backend actually answers prompts.
/// Implemented in Infrastructure (e.g. OpenAIService) so Application never
/// depends on a concrete AI SDK.
/// </summary>
public interface IAIService
{
    /// <summary>
    /// Sends a system prompt + user prompt to the underlying model and returns
    /// the raw text completion.
    /// </summary>
    Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default);
}
