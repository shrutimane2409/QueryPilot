using System.ComponentModel.DataAnnotations;

namespace QueryPilot.Application.DTOs;

/// <summary>Request body for POST /api/query/execute - run a caller-supplied SQL string through the safety pipeline.</summary>
public class ExecuteQueryRequest
{
    [Required]
    [MinLength(3)]
    public string Sql { get; set; } = string.Empty;
}
