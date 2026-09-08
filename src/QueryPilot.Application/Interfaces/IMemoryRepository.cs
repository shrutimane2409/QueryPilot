using QueryPilot.Domain.Entities;

namespace QueryPilot.Application.Interfaces;

/// <summary>Persistence port for <see cref="DatabaseMemory"/> entries, implemented in Infrastructure.</summary>
public interface IMemoryRepository
{
    Task<DatabaseMemory> CreateAsync(DatabaseMemory memory, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DatabaseMemory>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DatabaseMemory>> SearchAsync(string term, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
