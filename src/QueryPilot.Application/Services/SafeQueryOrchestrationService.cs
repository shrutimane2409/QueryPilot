using Microsoft.Extensions.Logging;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;

namespace QueryPilot.Application.Services;

/// <summary>
/// Implements the full Phase 1 pipeline:
///
///   natural language --&gt; IQueryService (AI) --&gt; SQL
///                     --&gt; ISqlSafetyValidator --&gt; approved?
///                          no  --&gt; blocked, nothing is executed
///                          yes --&gt; IQueryExecutionService --&gt; results
///
/// This is the single entry point the API should use for the "ask" experience;
/// it guarantees AI output is never executed without passing validation first.
/// </summary>
public class SafeQueryOrchestrationService : ISafeQueryOrchestrationService
{
    private readonly IQueryService _queryService;
    private readonly ISqlSafetyValidator _validator;
    private readonly IQueryExecutionService _executionService;
    private readonly ILogger<SafeQueryOrchestrationService> _logger;

    public SafeQueryOrchestrationService(
        IQueryService queryService,
        ISqlSafetyValidator validator,
        IQueryExecutionService executionService,
        ILogger<SafeQueryOrchestrationService> logger)
    {
        _queryService = queryService;
        _validator = validator;
        _executionService = executionService;
        _logger = logger;
    }

    public async Task<AskResponse> AskAsync(AskRequest request, CancellationToken cancellationToken = default)
    {
        var generated = await _queryService.GenerateSqlAsync(
            new QueryRequest { Prompt = request.Prompt, Tables = request.Tables },
            cancellationToken);

        var validation = _validator.Validate(generated.Sql);

        if (!validation.IsApproved)
        {
            _logger.LogWarning("Blocked AI-generated SQL for prompt '{Prompt}': {Reasons}", request.Prompt, string.Join("; ", validation.Reasons));
            return new AskResponse
            {
                Sql = generated.Sql,
                Approved = false,
                BlockReason = string.Join(" ", validation.Reasons)
            };
        }

        if (request.DryRun)
        {
            return new AskResponse
            {
                Sql = validation.SanitizedSql,
                Approved = true
            };
        }

        var result = await _executionService.ExecuteAsync(validation.SanitizedSql, cancellationToken);

        return new AskResponse
        {
            Sql = validation.SanitizedSql,
            Approved = true,
            Result = result
        };
    }
}
