namespace QueryPilot.Application.DTOs;

/// <summary>Read model for a stored memory entry.</summary>
public class MemoryDto
{
    public int Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

/// <summary>Payload for creating a new memory entry (POST /api/memory).</summary>
public class CreateMemoryDto
{
    public string Category { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
