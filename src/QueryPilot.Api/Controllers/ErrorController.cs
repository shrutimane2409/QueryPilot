using Microsoft.AspNetCore.Mvc;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;

namespace QueryPilot.Api.Controllers;

/// <summary>Diagnoses PostgreSQL error messages and suggests fixes.</summary>
[ApiController]
[Route("api/query")]
[Produces("application/json")]
public class ErrorController : ControllerBase
{
    private readonly IErrorResolutionService _errorResolutionService;

    public ErrorController(IErrorResolutionService errorResolutionService)
    {
        _errorResolutionService = errorResolutionService;
    }

    [HttpPost("explain-error")]
    [ProducesResponseType(typeof(ErrorResolutionResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ErrorResolutionResponse>> ExplainError([FromBody] ErrorResolutionRequest request, CancellationToken cancellationToken)
    {
        var result = await _errorResolutionService.ExplainErrorAsync(request, cancellationToken);
        return Ok(result);
    }
}
