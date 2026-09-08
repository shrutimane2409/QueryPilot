namespace QueryPilot.Domain.Enums;

/// <summary>Risk classification assigned to a SQL statement by the safety validator.</summary>
public enum SqlRiskLevel
{
    /// <summary>Single read-only SELECT/CTE statement. Safe to auto-execute.</summary>
    Safe = 0,

    /// <summary>Syntactically read-only but flagged for review (e.g. missing LIMIT, very broad scan).</summary>
    Caution = 1,

    /// <summary>Contains DDL/DML or other statements capable of mutating or destroying data. Always blocked.</summary>
    Blocked = 2
}
