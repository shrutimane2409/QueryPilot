using System.ComponentModel.DataAnnotations;

namespace QueryPilot.Application.DTOs;

/// <summary>Request body for POST /api/query/explain.</summary>
public class ExplanationRequest
{
    [Required]
    [MinLength(3)]
    public string Sql { get; set; } = string.Empty;
}
