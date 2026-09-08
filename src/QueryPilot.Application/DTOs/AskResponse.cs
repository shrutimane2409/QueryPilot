namespace QueryPilot.Application.DTOs;

/// <summary>Response body for POST /api/query/ask.</summary>
public class AskResponse
{
    public string Sql { get; set; } = string.Empty;

    public bool Approved { get; set; }

    public string? BlockReason { get; set; }

    public QueryExecutionResult? Result { get; set; }
}
