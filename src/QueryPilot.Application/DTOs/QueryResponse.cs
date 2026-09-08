namespace QueryPilot.Application.DTOs;

/// <summary>Response body returned from POST /api/query/generate.</summary>
public class QueryResponse
{
    public string Sql { get; set; } = string.Empty;

    public string? Warning { get; set; }

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
}
