using Dapper;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Entities;

namespace QueryPilot.Infrastructure.Database;

/// <summary>Dapper-backed persistence for <see cref="DatabaseMemory"/> against the database_memory table.</summary>
public class MemoryRepository : IMemoryRepository
{
    private readonly IPostgreSqlConnectionFactory _connectionFactory;

    public MemoryRepository(IPostgreSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // Dapper does not translate snake_case columns to PascalCase properties by default,
    // so every query below explicitly aliases created_at/updated_at to match DatabaseMemory.

    public async Task<DatabaseMemory> CreateAsync(DatabaseMemory memory, CancellationToken cancellationToken = default)
    {
        const string sql = """
            INSERT INTO database_memory (category, key, value, notes, created_at, updated_at)
            VALUES (@Category, @Key, @Value, @Notes, @CreatedAt, @UpdatedAt)
            RETURNING id, category, key, value, notes, created_at AS "CreatedAt", updated_at AS "UpdatedAt";
            """;

        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, memory, cancellationToken: cancellationToken);
        var result = await connection.QuerySingleAsync<DatabaseMemory>(command);
        return result;
    }

    public async Task<IReadOnlyList<DatabaseMemory>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, category, key, value, notes, created_at AS "CreatedAt", updated_at AS "UpdatedAt"
            FROM database_memory ORDER BY updated_at DESC;
            """;

        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, cancellationToken: cancellationToken);
        var results = await connection.QueryAsync<DatabaseMemory>(command);
        return results.ToList();
    }

    public async Task<IReadOnlyList<DatabaseMemory>> SearchAsync(string term, CancellationToken cancellationToken = default)
    {
        const string sql = """
            SELECT id, category, key, value, notes, created_at AS "CreatedAt", updated_at AS "UpdatedAt"
            FROM database_memory
            WHERE category ILIKE @Pattern OR key ILIKE @Pattern OR value ILIKE @Pattern OR notes ILIKE @Pattern
            ORDER BY updated_at DESC;
            """;

        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Pattern = $"%{term}%" }, cancellationToken: cancellationToken);
        var results = await connection.QueryAsync<DatabaseMemory>(command);
        return results.ToList();
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        const string sql = "DELETE FROM database_memory WHERE id = @Id;";

        using var connection = _connectionFactory.CreateConnection();
        var command = new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken);
        var affected = await connection.ExecuteAsync(command);
        return affected > 0;
    }
}
