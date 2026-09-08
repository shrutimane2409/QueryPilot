using Microsoft.AspNetCore.Mvc;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;

namespace QueryPilot.Api.Controllers;

/// <summary>CRUD for the "memory" entries that give the AI extra schema/business context.</summary>
[ApiController]
[Route("api/memory")]
[Produces("application/json")]
public class MemoryController : ControllerBase
{
    private readonly IMemoryService _memoryService;

    public MemoryController(IMemoryService memoryService)
    {
        _memoryService = memoryService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(MemoryDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<MemoryDto>> Create([FromBody] CreateMemoryDto dto, CancellationToken cancellationToken)
    {
        var created = await _memoryService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetAll), new { }, created);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<MemoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MemoryDto>>> GetAll(CancellationToken cancellationToken)
    {
        var results = await _memoryService.GetAllAsync(cancellationToken);
        return Ok(results);
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<MemoryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MemoryDto>>> Search([FromQuery] string term, CancellationToken cancellationToken)
    {
        var results = await _memoryService.SearchAsync(term, cancellationToken);
        return Ok(results);
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await _memoryService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
