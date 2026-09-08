using System.ComponentModel.DataAnnotations;

namespace QueryPilot.Application.DTOs;

/// <summary>
/// Request body for POST /api/query/ask - the full natural-language pipeline:
/// generate SQL, validate it for safety, and (if approved) execute it.
/// </summary>
public class AskRequest
{
    [Required]
    [MinLength(3)]
    public string Prompt { get; set; } = string.Empty;

    public List<string>? Tables { get; set; }

    /// <summary>If true, generate and validate the SQL but never execute it.</summary>
    public bool DryRun { get; set; } = false;
}
