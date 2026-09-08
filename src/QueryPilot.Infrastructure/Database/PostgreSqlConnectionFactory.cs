using System.Data;
using Microsoft.Extensions.Options;
using Npgsql;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.Database;

/// <summary>Creates Npgsql connections. Kept behind an interface so services stay testable.</summary>
public interface IPostgreSqlConnectionFactory
{
    /// <summary>Read/write connection - used only by the memory store.</summary>
    IDbConnection CreateConnection();

    /// <summary>
    /// Connection used to execute AI-generated SQL. Uses Database:ReadOnlyConnectionString
    /// when configured (ideally a Postgres role with SELECT-only grants), otherwise falls
    /// back to the main connection string.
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

    public IDbConnection CreateReadOnlyConnection() =>
        new NpgsqlConnection(string.IsNullOrWhiteSpace(_options.ReadOnlyConnectionString)
            ? _options.ConnectionString
            : _options.ReadOnlyConnectionString);
}
