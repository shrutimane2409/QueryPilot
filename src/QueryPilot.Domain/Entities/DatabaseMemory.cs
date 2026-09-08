namespace QueryPilot.Domain.Entities;

/// <summary>
/// Represents a single piece of "memory" the AI can use as context when generating
/// or explaining SQL - e.g. schema notes, business rules, naming conventions.
/// </summary>
public class DatabaseMemory
{
    public int Id { get; set; }

    /// <summary>Logical grouping, e.g. "schema", "business-rule", "convention".</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>Short lookup key, e.g. a table name.</summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>The actual content the AI should be aware of.</summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>Optional free-form notes for humans and/or the AI.</summary>
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
