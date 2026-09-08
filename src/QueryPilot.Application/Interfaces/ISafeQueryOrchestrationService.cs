using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>
/// The end-to-end pipeline described in the architecture:
/// natural language -&gt; AI -&gt; SQL -&gt; safety validation -&gt; (approved) execution -&gt; results.
/// </summary>
public interface ISafeQueryOrchestrationService
{
    Task<AskResponse> AskAsync(AskRequest request, CancellationToken cancellationToken = default);
}
