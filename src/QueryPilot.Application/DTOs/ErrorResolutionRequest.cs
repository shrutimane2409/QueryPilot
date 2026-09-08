using System.ComponentModel.DataAnnotations;

namespace QueryPilot.Application.DTOs;

/// <summary>Request body for POST /api/query/explain-error.</summary>
public class ErrorResolutionRequest
{
    [Required]
    public string Error { get; set; } = string.Empty;

    /// <summary>Optional: the SQL that produced the error, for extra context.</summary>
    public string? Sql { get; set; }
}
