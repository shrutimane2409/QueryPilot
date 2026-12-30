using System.Data;
using Microsoft.Extensions.Options;
using Npgsql;
using QueryPilot.Domain.Exceptions;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.Database;

/// <summary>Creates Npgsql connections. Kept behind an interface so services stay testable.</summary>
public interface IPostgreSqlConnectionFactory
{
    /// <summary>Read/write connection - used only by the memory store.</summary>
    IDbConnection CreateConnection();

    /// <summary>
    /// Connection used to execute AI-generated SQL. Uses Database:ReadOnlyConnectionString
    /// with a separate PostgreSQL role restricted to approved data. Never falls back
    /// to the memory-store connection.
    /// </summary>
    IDbConnection CreateReadOnlyConnection();
}

public class PostgreSqlConnectionFactory : IPostgreSqlConnectionFactory
{
    private readonly DatabaseOptions _options;

    public PostgreSqlConnectionFactory(IOptions<DatabaseOptions> options)
    {
        _options = options.Value;
    }

    public IDbConnection CreateConnection() => new NpgsqlConnection(_options.ConnectionString);

    public IDbConnection CreateReadOnlyConnection()
    {
        if (string.IsNullOrWhiteSpace(_options.ReadOnlyConnectionString))
        {
            throw new QueryPilotException(
                "A separate read-only database connection must be configured.", 503);
        }

        var reader = new NpgsqlConnectionStringBuilder(_options.ReadOnlyConnectionString);
        var writer = new NpgsqlConnectionStringBuilder(_options.ConnectionString);
        if (string.IsNullOrWhiteSpace(reader.Username) ||
            string.Equals(reader.Username, writer.Username, StringComparison.Ordinal))
        {
            throw new QueryPilotException(
                "The query reader must use a different explicit database username from the memory store.", 503);
        }

        return new NpgsqlConnection(reader.ConnectionString);
    }
}
