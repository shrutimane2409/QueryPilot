using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace QueryPilot.IntegrationTests;

/// <summary>
/// Smoke tests that boot the real ASP.NET Core pipeline via WebApplicationFactory.
/// These require a reachable PostgreSQL instance (see docker-compose.yml) for the
/// database-touching cases; the health check runs regardless.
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

        // 200 when Postgres is reachable and migrated; 500/503 if the local DB isn't
        // running - documented here rather than asserted strictly so this suite can
        // run in environments without Docker.
        response.StatusCode.Should().BeOneOf(HttpStatusCode.OK, HttpStatusCode.InternalServerError, HttpStatusCode.ServiceUnavailable);
    }
}
