using FluentAssertions;
using Moq;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Application.Services;
using QueryPilot.Domain.Entities;
using QueryPilot.Domain.Exceptions;
using Xunit;

namespace QueryPilot.UnitTests;

public class MemoryServiceTests
{
    private readonly Mock<IMemoryRepository> _repository = new();
    private readonly MemoryService _sut;

    public MemoryServiceTests()
    {
        _sut = new MemoryService(_repository.Object);
    }

    [Fact]
    public async Task CreateAsync_PersistsAndReturnsDto()
    {
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<DatabaseMemory>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((DatabaseMemory m, CancellationToken _) => { m.Id = 42; return m; });

        var dto = new CreateMemoryDto { Category = "schema", Key = "customers", Value = "Stores customers" };

        var result = await _sut.CreateAsync(dto);

        result.Id.Should().Be(42);
        result.Category.Should().Be("schema");
        _repository.Verify(r => r.CreateAsync(It.IsAny<DatabaseMemory>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ThrowsWhenRequiredFieldsAreMissing()
    {
        var dto = new CreateMemoryDto { Category = "", Key = "customers", Value = "x" };

        var act = () => _sut.CreateAsync(dto);

        await act.Should().ThrowAsync<QueryPilotException>();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsNotFoundWhenRepositoryReportsNoRowsAffected()
    {
        _repository.Setup(r => r.DeleteAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        var act = () => _sut.DeleteAsync(999);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task SearchAsync_FallsBackToGetAllWhenTermIsEmpty()
    {
        _repository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DatabaseMemory> { new() { Id = 1, Category = "schema", Key = "x", Value = "y" } });

        var results = await _sut.SearchAsync("   ");

        results.Should().HaveCount(1);
        _repository.Verify(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
