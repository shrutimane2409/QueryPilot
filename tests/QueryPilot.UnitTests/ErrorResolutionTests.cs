using FluentAssertions;
using Moq;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Application.Services;
using Xunit;

namespace QueryPilot.UnitTests;

public class ErrorResolutionTests
{
    private readonly Mock<IAIService> _aiService = new();
    private readonly Mock<IDatabaseService> _databaseService = new();
    private readonly ErrorResolutionService _sut;

    public ErrorResolutionTests()
    {
        _databaseService
            .Setup(d => d.GetSchemaDescriptionAsync(null, It.IsAny<CancellationToken>()))
            .ReturnsAsync("TABLE customers (\n    id integer NOT NULL\n)\n");

        _sut = new ErrorResolutionService(_aiService.Object, _databaseService.Object);
    }

    [Fact]
    public async Task ExplainErrorAsync_ParsesNumberedFixesAndSuggestedSql()
    {
        _aiService
            .Setup(a => a.CompleteAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                "The column user_name does not exist on the customers table.\n" +
                "1. Check the table schema.\n" +
                "2. Use the correct column name.\n" +
                "SUGGESTED_SQL: SELECT column_name FROM information_schema.columns WHERE table_name = 'customers';");

        var result = await _sut.ExplainErrorAsync(new ErrorResolutionRequest { Error = "column \"user_name\" does not exist" });

        result.SuggestedFixes.Should().HaveCount(2);
        result.SuggestedSql.Should().Contain("information_schema.columns");
        result.Explanation.Should().Contain("customers table");
    }
}
