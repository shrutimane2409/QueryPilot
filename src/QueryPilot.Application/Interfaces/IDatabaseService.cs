namespace QueryPilot.Application.Interfaces;

/// <summary>
/// Provides read-only access to the target PostgreSQL database's schema,
/// used to give the AI enough context to generate accurate SQL.
/// </summary>
public interface IDatabaseService
{
    /// <summary>
    /// Returns a compact textual description of the schema (tables, columns, types)
    /// suitable for inclusion in an AI prompt. If <paramref name="tables"/> is
    /// provided, only those tables are described.
    /// </summary>
    Task<string> GetSchemaDescriptionAsync(IReadOnlyList<string>? tables = null, CancellationToken cancellationToken = default);
}
