using QueryPilot.Application.DTOs;

namespace QueryPilot.Application.Interfaces;

/// <summary>Manages the persistent "memory" entries used to give the AI extra context.</summary>
public interface IMemoryService
{
    Task<MemoryDto> CreateAsync(CreateMemoryDto dto, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MemoryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MemoryDto>> SearchAsync(string term, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
