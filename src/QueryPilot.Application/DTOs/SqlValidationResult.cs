using QueryPilot.Domain.Enums;

namespace QueryPilot.Application.DTOs;

/// <summary>Result of running a SQL statement through the safety validator.</summary>
public class SqlValidationResult
{
    public bool IsApproved { get; set; }

    public SqlRiskLevel RiskLevel { get; set; }

    public List<string> Reasons { get; set; } = new();

    /// <summary>The SQL as it will actually be executed (e.g. with an enforced LIMIT appended).</summary>
    public string SanitizedSql { get; set; } = string.Empty;

    public static SqlValidationResult Approved(string sanitizedSql, SqlRiskLevel risk = SqlRiskLevel.Safe, List<string>? notes = null) =>
        new()
        {
            IsApproved = true,
            RiskLevel = risk,
            SanitizedSql = sanitizedSql,
            Reasons = notes ?? new List<string>()
        };

    public static SqlValidationResult Blocked(List<string> reasons, string originalSql) =>
        new()
        {
            IsApproved = false,
            RiskLevel = SqlRiskLevel.Blocked,
            Reasons = reasons,
            SanitizedSql = originalSql
        };
}
