using Microsoft.AspNetCore.Mvc;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;

namespace QueryPilot.Api.Controllers;

/// <summary>Plain-English explanations of SQL queries.</summary>
[ApiController]
[Route("api/query")]
[Produces("application/json")]
public class ExplanationController : ControllerBase
{
    private readonly IExplanationService _explanationService;

    public ExplanationController(IExplanationService explanationService)
    {
        _explanationService = explanationService;
    }

    [HttpPost("explain")]
    [ProducesResponseType(typeof(ExplanationResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ExplanationResponse>> Explain([FromBody] ExplanationRequest request, CancellationToken cancellationToken)
    {
        var result = await _explanationService.ExplainSqlAsync(request, cancellationToken);
        return Ok(result);
    }
}
