using System.Text;
using Dapper;
using Microsoft.Extensions.Logging;
using QueryPilot.Application.Interfaces;

namespace QueryPilot.Infrastructure.Database;

public class DatabaseService : IDatabaseService
{
    private readonly IPostgreSqlConnectionFactory _connectionFactory;
    private readonly ILogger<DatabaseService> _logger;

    private const string SchemaQuery = """
        SELECT
            c.table_name,
            c.column_name,
            c.data_type,
            c.is_nullable
        FROM information_schema.columns c
        JOIN information_schema.tables t
            ON t.table_name = c.table_name
            AND t.table_schema = c.table_schema
        WHERE c.table_schema = 'public'
            AND t.table_type = 'BASE TABLE'
        ORDER BY c.table_name, c.ordinal_position;
        """;

    private const string SchemaQueryForTables = """
        SELECT
            c.table_name,
            c.column_name,
            c.data_type,
            c.is_nullable
        FROM information_schema.columns c
        JOIN information_schema.tables t
            ON t.table_name = c.table_name
            AND t.table_schema = c.table_schema
        WHERE c.table_schema = 'public'
            AND t.table_type = 'BASE TABLE'
            AND c.table_name = ANY(@tables)
        ORDER BY c.table_name, c.ordinal_position;
        """;

    public DatabaseService(
        IPostgreSqlConnectionFactory connectionFactory,
        ILogger<DatabaseService> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<string> GetSchemaDescriptionAsync(
        IReadOnlyList<string>? tables = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var connection =
                _connectionFactory.CreateReadOnlyConnection();

            IEnumerable<ColumnRow> rows;

            if (tables is { Count: > 0 })
            {
                rows = await connection.QueryAsync<ColumnRow>(
                    new CommandDefinition(
                        SchemaQueryForTables,
                        new { tables = tables.ToArray() },
                        cancellationToken: cancellationToken));
            }
            else
            {
                rows = await connection.QueryAsync<ColumnRow>(
                    new CommandDefinition(
                        SchemaQuery,
                        cancellationToken: cancellationToken));
            }

            var rowList = rows.ToList();

            if (rowList.Count == 0)
            {
                return "(no schema available)";
            }

            var sb = new StringBuilder();

            foreach (var group in rowList.GroupBy(r => r.table_name))
            {
                sb.AppendLine($"TABLE {group.Key} (");

                foreach (var col in group)
                {
                    var nullable =
                        col.is_nullable == "YES"
                            ? "NULL"
                            : "NOT NULL";

                    sb.AppendLine(
                        $"    {col.column_name} {col.data_type} {nullable}");
                }

                sb.AppendLine(")");
            }

            return sb.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Could not read schema from the database.");

            return "(no schema available)";
        }
    }

    private class ColumnRow
    {
        public string table_name { get; set; } = string.Empty;
        public string column_name { get; set; } = string.Empty;
        public string data_type { get; set; } = string.Empty;
        public string is_nullable { get; set; } = string.Empty;
    }
}