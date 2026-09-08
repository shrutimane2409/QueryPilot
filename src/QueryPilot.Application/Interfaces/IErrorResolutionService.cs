using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>Diagnoses PostgreSQL error messages and proposes fixes.</summary>
public interface IErrorResolutionService
{
    Task<ErrorResolutionResponse> ExplainErrorAsync(ErrorResolutionRequest request, CancellationToken cancellationToken = default);
}
