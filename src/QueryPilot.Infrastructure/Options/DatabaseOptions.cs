namespace QueryPilot.Infrastructure.Options;

/// <summary>"Database" section of appsettings.json.</summary>
public class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Standard read/write Npgsql connection string, used for the memory store.</summary>
    public string ConnectionString { get; set; } = string.Empty;

    /// <summary>
    /// Connection string for a role with SELECT-only privileges, used to execute
    /// AI-generated queries. Falls back to <see cref="ConnectionString"/> if not set
    /// (fine for local dev, NOT recommended for production).
    /// </summary>
    public string? ReadOnlyConnectionString { get; set; }

    public int CommandTimeoutSeconds { get; set; } = 10;

    public int MaxRows { get; set; } = 500;
}
