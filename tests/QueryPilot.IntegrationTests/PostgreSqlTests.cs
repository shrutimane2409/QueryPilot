using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using QueryPilot.Infrastructure.Options;
using QueryPilot.Domain.Exceptions;
using Npgsql;
using QueryPilot.Application.DTOs;
using QueryPilot.Infrastructure.Database;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace QueryPilot.IntegrationTests;

/// <summary>
/// Smoke tests that boot the real ASP.NET Core pipeline via WebApplicationFactory.
/// These require a reachable PostgreSQL instance (see docker-compose.yml) for the
/// database-touching cases. CI provisions the schema and restricted reader role.
///
/// Run locally with: docker compose up -d postgres &amp;&amp; dotnet test tests/QueryPilot.IntegrationTests
/// </summary>
public class PostgreSqlTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public PostgreSqlTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthy()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/health");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task MemoryEndpoint_GetAll_ReturnsSuccessGivenADatabaseConnection()
    {
        var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/memory");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Execute_SelectsDemoData()
    {
        var client = _factory.CreateClient();
        var result = await client.PostAsJsonAsync("/api/query/execute", new { sql = "SELECT id, name FROM customers WHERE country = 'Ireland'" });
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await result.Content.ReadFromJsonAsync<QueryExecutionResult>();
        payload.Should().NotBeNull();
        payload!.RowCount.Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public async Task Execute_EnforcesReturnedRowCapEvenWithLargerSqlLimit()
    {
        var client = _factory.CreateClient();
        var result = await client.PostAsJsonAsync("/api/query/execute", new { sql = "SELECT n FROM generate_series(1, 501) AS n LIMIT 501" });
        result.StatusCode.Should().Be(HttpStatusCode.OK);
        var payload = await result.Content.ReadFromJsonAsync<QueryExecutionResult>();
        payload.Should().NotBeNull();
        payload!.RowCount.Should().Be(500);
        payload.Rows.Should().HaveCount(500);
        payload.Truncated.Should().BeTrue();
    }

    [Fact]
    public async Task Execute_RejectsMutationAtApplicationGate()
    {
        var client = _factory.CreateClient();
        var result = await client.PostAsJsonAsync("/api/query/execute", new { sql = "DELETE FROM customers" });
        result.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Execute_ReaderCannotReadApplicationMemory()
    {
        var client = _factory.CreateClient();
        var result = await client.PostAsJsonAsync("/api/query/execute", new { sql = "SELECT id FROM database_memory" });
        result.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task ReaderCannotWriteEvenOutsideReadOnlyTransaction()
    {
        var factory = _factory.Services.GetRequiredService<IPostgreSqlConnectionFactory>();
        await using var connection = (NpgsqlConnection)factory.CreateReadOnlyConnection();
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE public.customers SET country = country WHERE false";
        var error = await Assert.ThrowsAsync<PostgresException>(() => command.ExecuteNonQueryAsync());
        error.SqlState.Should().Be("42501");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Host=localhost;Database=querypilot;Username=querypilot;Password=other")]
    public void MissingOrSharedReaderConfigurationFailsClosed(string? reader)
    {
        var factory = new PostgreSqlConnectionFactory(Options.Create(new DatabaseOptions
        {
            ConnectionString = "Host=localhost;Database=querypilot;Username=querypilot;Password=demo",
            ReadOnlyConnectionString = reader
        }));

        var error = Assert.Throws<QueryPilotException>(() => factory.CreateReadOnlyConnection());
        error.StatusCode.Should().Be(503);
    }
}
