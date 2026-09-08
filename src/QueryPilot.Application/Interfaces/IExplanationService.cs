using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>Explains an existing SQL query in plain English.</summary>
public interface IExplanationService
{
    Task<ExplanationResponse> ExplainSqlAsync(ExplanationRequest request, CancellationToken cancellationToken = default);
}
