namespace QueryPilot.Application.DTOs;

/// <summary>Response body returned from POST /api/query/explain.</summary>
public class ExplanationResponse
{
    public string Summary { get; set; } = string.Empty;

    public List<string> Steps { get; set; } = new();
}
