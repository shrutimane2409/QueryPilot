using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.Database;

public class QueryRepository : IQueryExecutionService
{
    private readonly IPostgreSqlConnectionFactory _connectionFactory;
    private readonly DatabaseOptions _options;
    private readonly ILogger<QueryRepository> _logger;

    public QueryRepository(
        IPostgreSqlConnectionFactory connectionFactory,
        IOptions<DatabaseOptions> options,
        ILogger<QueryRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<QueryExecutionResult> ExecuteAsync(
        string sql,
        CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        await using var connection =
            (NpgsqlConnection)_connectionFactory.CreateReadOnlyConnection();

        await connection.OpenAsync(cancellationToken);

        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            await using (var guard = connection.CreateCommand())
            {
                guard.Transaction = transaction;
                guard.CommandText =
                    $"SET TRANSACTION READ ONLY; " +
                    $"SET LOCAL statement_timeout = {_options.CommandTimeoutSeconds * 1000};";

                await guard.ExecuteNonQueryAsync(cancellationToken);
            }

            await using var command = connection.CreateCommand();

            command.CommandText = sql;
            command.CommandTimeout = _options.CommandTimeoutSeconds;
            command.Transaction = transaction;

            var columns = new List<string>();
            var rows = new List<Dictionary<string, object?>>();
            var truncated = false;

            // The reader must be disposed BEFORE the transaction is rolled back.
            await using (var reader =
                await command.ExecuteReaderAsync(cancellationToken))
            {
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    columns.Add(reader.GetName(i));
                }

                while (await reader.ReadAsync(cancellationToken))
                {
                    if (rows.Count >= _options.MaxRows)
                    {
                        truncated = true;
                        break;
                    }

                    var row = new Dictionary<string, object?>();

                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        row[columns[i]] =
                            reader.IsDBNull(i)
                                ? null
                                : reader.GetValue(i);
                    }

                    rows.Add(row);
                }
            }

            // Reader has now been disposed.
            await transaction.RollbackAsync(cancellationToken);

            stopwatch.Stop();

            return new QueryExecutionResult
            {
                Columns = columns,
                Rows = rows,
                RowCount = rows.Count,
                Truncated = truncated,
                ExecutionTimeMs = stopwatch.ElapsedMilliseconds
            };
        }
        catch (PostgresException ex)
        {
            await SafeRollbackAsync(transaction, cancellationToken);

            _logger.LogError(
                ex,
                "PostgreSQL rejected the query: {Sql}",
                sql);

            throw new QueryPilotException(
                $"The database rejected the query: {ex.MessageText}",
                422);
        }
        catch (NpgsqlException ex)
        {
            await SafeRollbackAsync(transaction, cancellationToken);

            _logger.LogError(
                ex,
                "Connection error while executing query.",
                sql);

            throw new QueryPilotException(
                "Could not reach the database. Check the connection string and that PostgreSQL is running.",
                503);
        }
    }

    private async Task SafeRollbackAsync(
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        try
        {
            await transaction.RollbackAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                ex,
                "Transaction rollback failed.");
        }
    }
}