using System.ComponentModel.DataAnnotations;

namespace QueryPilot.Application.DTOs;

/// <summary>Request body for POST /api/query/generate.</summary>
public class QueryRequest
{
    [Required]
    [MinLength(3)]
    public string Prompt { get; set; } = string.Empty;

    /// <summary>Optional: restrict schema context to specific tables.</summary>
    public List<string>? Tables { get; set; }
}
