namespace QueryPilot.Infrastructure.Options;

/// <summary>"Database" section of appsettings.json.</summary>
public class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Standard read/write Npgsql connection string, used for the memory store.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Connection string for a role with SELECT-only privileges, used to execute
    /// AI-generated queries. Must be configured separately from the memory-store
    /// connection; query execution fails closed if it is missing.
    /// </summary>
    public string? ReadOnlyConnectionString { get; set; }

    public int CommandTimeoutSeconds { get; set; } = 10;

    public int MaxRows { get; set; } = 500;
}
