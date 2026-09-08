namespace QueryPilot.Application.DTOs;

/// <summary>Tabular result of executing a validated SQL statement.</summary>
public class QueryExecutionResult
{
    public List<string> Columns { get; set; } = new();

    public List<Dictionary<string, object?>> Rows { get; set; } = new();

    public int RowCount { get; set; }

    /// <summary>True if results were cut off by the server-side row limit.</summary>
    public bool Truncated { get; set; }

    public long ExecutionTimeMs { get; set; }
}
