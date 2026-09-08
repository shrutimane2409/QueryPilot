using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>
/// Statically analyses a SQL statement before it is ever sent to the database.
/// This is the "Safe SQL Engine" gate: AI-generated SQL is never trusted blindly.
/// </summary>
public interface ISqlSafetyValidator
{
    SqlValidationResult Validate(string sql);
}
