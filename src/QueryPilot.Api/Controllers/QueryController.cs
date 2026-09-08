using Microsoft.AspNetCore.Mvc;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;

namespace QueryPilot.Api.Controllers;

/// <summary>
/// SQL generation and the safe end-to-end "ask" pipeline
/// (natural language -&gt; AI -&gt; SQL -&gt; safety validation -&gt; execution).
/// </summary>
[ApiController]
[Route("api/query")]
[Produces("application/json")]
public class QueryController : ControllerBase
{
    private readonly IQueryService _queryService;
    private readonly ISafeQueryOrchestrationService _orchestrationService;
    private readonly ISqlSafetyValidator _sqlSafetyValidator;
    private readonly IQueryExecutionService _executionService;

    public QueryController(
        IQueryService queryService,
        ISafeQueryOrchestrationService orchestrationService,
        ISqlSafetyValidator sqlSafetyValidator,
        IQueryExecutionService executionService)
    {
        _queryService = queryService;
        _orchestrationService = orchestrationService;
        _sqlSafetyValidator = sqlSafetyValidator;
        _executionService = executionService;
    }

    /// <summary>Generate SQL from a natural language prompt. Does not execute it.</summary>
    [HttpPost("generate")]
    [ProducesResponseType(typeof(QueryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<QueryResponse>> Generate([FromBody] QueryRequest request, CancellationToken cancellationToken)
    {
        var result = await _queryService.GenerateSqlAsync(request, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// The full pipeline: generate SQL for the prompt, run it through the Safe SQL
    /// Engine, and - if approved - execute it and return the results.
    /// Set "dryRun": true to generate + validate without executing.
    /// </summary>
    [HttpPost("ask")]
    [ProducesResponseType(typeof(AskResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AskResponse>> Ask([FromBody] AskRequest request, CancellationToken cancellationToken)
    {
        var result = await _orchestrationService.AskAsync(request, cancellationToken);

        if (!result.Approved)
        {
            // 200 with Approved=false so the frontend can render the block reason inline,
            // rather than treating it as a hard HTTP error.
            return Ok(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Runs caller-supplied SQL through the Safe SQL Engine (no AI call). Useful for a
    /// frontend "Execute" button once the user has reviewed or hand-edited generated SQL.
    /// Throws UnsafeSqlException (-&gt; 403) if the statement is rejected.
    /// </summary>
    [HttpPost("execute")]
    [ProducesResponseType(typeof(QueryExecutionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<QueryExecutionResult>> Execute([FromBody] ExecuteQueryRequest request, CancellationToken cancellationToken)
    {
        var validation = _sqlSafetyValidator.Validate(request.Sql);

        if (!validation.IsApproved)
        {
            throw new UnsafeSqlException(validation.Reasons);
        }

        var result = await _executionService.ExecuteAsync(validation.SanitizedSql, cancellationToken);
        return Ok(result);
    }
}
