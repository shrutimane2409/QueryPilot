using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>
/// Executes SQL that has already passed <see cref="ISqlSafetyValidator"/>, against
/// a read-only database role, with a row limit and timeout enforced.
/// </summary>
public interface IQueryExecutionService
{
    Task<QueryExecutionResult> ExecuteAsync(string sql, CancellationToken cancellationToken = default);
}
