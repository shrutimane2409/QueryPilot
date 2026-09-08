using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Entities;
using QueryPilot.Domain.Exceptions;

namespace QueryPilot.Application.Services;

/// <summary>Manages stored context entries ("memory") that get injected into AI prompts.</summary>
public class MemoryService : IMemoryService
{
    private readonly IMemoryRepository _repository;

    public MemoryService(IMemoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<MemoryDto> CreateAsync(CreateMemoryDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dto.Category) || string.IsNullOrWhiteSpace(dto.Key) || string.IsNullOrWhiteSpace(dto.Value))
        {
            throw new QueryPilotException("Category, Key and Value are all required.");
        }

        var entity = new DatabaseMemory
        {
            Category = dto.Category.Trim(),
            Key = dto.Key.Trim(),
            Value = dto.Value.Trim(),
            Notes = dto.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var created = await _repository.CreateAsync(entity, cancellationToken);
        return ToDto(created);
    }

    public async Task<IReadOnlyList<MemoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entries = await _repository.GetAllAsync(cancellationToken);
        return entries.Select(ToDto).ToList();
    }

    public async Task<IReadOnlyList<MemoryDto>> SearchAsync(string term, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(term))
        {
            return await GetAllAsync(cancellationToken);
        }

        var entries = await _repository.SearchAsync(term.Trim(), cancellationToken);
        return entries.Select(ToDto).ToList();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var deleted = await _repository.DeleteAsync(id, cancellationToken);
        if (!deleted)
        {
            throw new NotFoundException($"Memory entry with id {id} was not found.");
        }
    }

    private static MemoryDto ToDto(DatabaseMemory entity) => new()
    {
        Id = entity.Id,
        Category = entity.Category,
        Key = entity.Key,
        Value = entity.Value,
        Notes = entity.Notes,
        CreatedAt = entity.CreatedAt,
        UpdatedAt = entity.UpdatedAt
    };
}
