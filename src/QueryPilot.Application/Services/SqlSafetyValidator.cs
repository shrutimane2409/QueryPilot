using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Enums;

namespace QueryPilot.Application.Services;

/// <summary>
/// Pure, deterministic (no AI, no I/O) safety gate for SQL statements.
/// This is what stands between "the model produced some text" and "the database
/// actually ran it": AI-generated SQL is never executed without passing through here.
///
/// Policy, in order:
///  1. Reject empty input.
///  2. Strip trailing semicolon/whitespace, then reject if more than one statement remains
///     (naive statement-splitting on unquoted semicolons) - no batches, no stacked queries.
///  3. Reject SQL comments (-- and /* */) since they're a common injection/obfuscation vector
///     and are never needed in a generated query.
///  4. Reject any statement that doesn't start with SELECT or WITH (a CTE feeding a SELECT).
///  5. Reject if any blocklisted keyword appears as a standalone token anywhere in the
///     statement (covers keywords hidden after a CTE, in a subquery, etc.) - this includes
///     DDL (DROP/CREATE/ALTER/TRUNCATE), DML (INSERT/UPDATE/DELETE/MERGE/COPY), privilege
///     changes (GRANT/REVOKE), and execution/administration functions (pg_read_file,
///     pg_terminate_backend, dblink, COPY ... TO/FROM PROGRAM, etc.).
///  6. Flag (Caution, not Blocked) queries with no LIMIT clause, and auto-append one so a
///     runaway SELECT can't return unbounded rows.
/// </summary>
public class SqlSafetyValidator : ISqlSafetyValidator
{
    private const int DefaultRowLimit = 500;

    private static readonly string[] BlockedKeywords =
    {
        "INSERT", "UPDATE", "DELETE", "MERGE", "UPSERT",
        "DROP", "CREATE", "ALTER", "TRUNCATE", "RENAME",
        "GRANT", "REVOKE",
        "COPY", "CALL", "EXECUTE", "EXEC", "DO",
        "VACUUM", "ANALYZE", "REINDEX", "CLUSTER", "REFRESH",
        "LISTEN", "NOTIFY", "UNLISTEN",
        "SET", "RESET", "SHOW",
        "BEGIN", "COMMIT", "ROLLBACK", "SAVEPOINT",
        "PG_READ_FILE", "PG_READ_BINARY_FILE", "PG_WRITE_FILE",
        "PG_TERMINATE_BACKEND", "PG_CANCEL_BACKEND",
        "DBLINK", "LO_IMPORT", "LO_EXPORT"
    };

    private readonly ILogger<SqlSafetyValidator> _logger;

    public SqlSafetyValidator(ILogger<SqlSafetyValidator> logger)
    {
        _logger = logger;
    }

    public SqlValidationResult Validate(string sql)
    {
        var reasons = new List<string>();

        if (string.IsNullOrWhiteSpace(sql))
        {
            return SqlValidationResult.Blocked(new List<string> { "SQL statement is empty." }, sql ?? string.Empty);
        }

        var trimmed = sql.Trim();

        // --- comments are never allowed: strip nothing, just reject outright ---
        if (Regex.IsMatch(trimmed, @"--") || trimmed.Contains("/*"))
        {
            reasons.Add("SQL comments are not permitted in generated queries.");
        }

        // --- single statement only ---
        var withoutTrailingSemicolon = Regex.Replace(trimmed, @";\s*$", "");
        var statementCount = SplitOnUnquotedSemicolons(withoutTrailingSemicolon).Count;
        if (statementCount > 1)
        {
            reasons.Add("Multiple SQL statements were detected; only a single statement is allowed.");
        }

        // --- must be a read-only SELECT (optionally via a CTE) ---
        var startsReadOnly = Regex.IsMatch(withoutTrailingSemicolon.TrimStart(), @"^(SELECT|WITH)\b", RegexOptions.IgnoreCase);
        if (!startsReadOnly)
        {
            reasons.Add("Only SELECT statements (optionally with a leading WITH/CTE) are allowed.");
        }

        // --- blocklisted keywords anywhere as a standalone token ---
        var hits = BlockedKeywords
            .Where(keyword => Regex.IsMatch(withoutTrailingSemicolon, $@"\b{Regex.Escape(keyword)}\b", RegexOptions.IgnoreCase))
            .ToList();

        if (hits.Count > 0)
        {
            reasons.Add($"Blocked keyword(s) detected: {string.Join(", ", hits)}.");
        }

        if (reasons.Count > 0)
        {
            _logger.LogWarning("SQL blocked by safety validator: {Reasons} | SQL: {Sql}", string.Join("; ", reasons), sql);
            return SqlValidationResult.Blocked(reasons, sql);
        }

        // --- passed the hard gates; apply soft policy (row limit) ---
        var notes = new List<string>();
        var risk = SqlRiskLevel.Safe;
        var sanitized = withoutTrailingSemicolon;

        if (!Regex.IsMatch(sanitized, @"\bLIMIT\s+\d+\b", RegexOptions.IgnoreCase))
        {
            sanitized = $"{sanitized}\nLIMIT {DefaultRowLimit}";
            notes.Add($"No LIMIT was present; one was added automatically (LIMIT {DefaultRowLimit}).");
            risk = SqlRiskLevel.Caution;
        }

        return SqlValidationResult.Approved(sanitized, risk, notes);
    }

    /// <summary>Naive split on semicolons that are not inside a single- or double-quoted string.</summary>
    private static List<string> SplitOnUnquotedSemicolons(string sql)
    {
        var parts = new List<string>();
        var current = 0;
        var inSingleQuote = false;
        var inDoubleQuote = false;

        for (var i = 0; i < sql.Length; i++)
        {
            var c = sql[i];
            if (c == '\'' && !inDoubleQuote) inSingleQuote = !inSingleQuote;
            else if (c == '"' && !inSingleQuote) inDoubleQuote = !inDoubleQuote;
            else if (c == ';' && !inSingleQuote && !inDoubleQuote)
            {
                var segment = sql[current..i].Trim();
                if (segment.Length > 0) parts.Add(segment);
                current = i + 1;
            }
        }

        var last = sql[current..].Trim();
        if (last.Length > 0) parts.Add(last);

        return parts;
    }
}
