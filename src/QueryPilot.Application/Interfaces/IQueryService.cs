using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>Generates SQL from a natural language prompt.</summary>
public interface IQueryService
{
    Task<QueryResponse> GenerateSqlAsync(QueryRequest request, CancellationToken cancellationToken = default);
}
