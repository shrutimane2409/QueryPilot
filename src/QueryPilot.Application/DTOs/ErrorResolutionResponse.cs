namespace QueryPilot.Application.DTOs;

/// <summary>Response body returned from POST /api/query/explain-error.</summary>
public class ErrorResolutionResponse
{
    public string Explanation { get; set; } = string.Empty;

    public List<string> SuggestedFixes { get; set; } = new();

    public string? SuggestedSql { get; set; }
}
