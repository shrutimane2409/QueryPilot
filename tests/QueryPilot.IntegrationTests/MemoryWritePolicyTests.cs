using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using QueryPilot.Api.Controllers;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using Xunit;

namespace QueryPilot.IntegrationTests;

public class MemoryWritePolicyTests
{
    [Theory]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    [InlineData("Development", true)]
    public async Task MemoryWritePolicyMatchesEnvironment(string environment, bool writesAllowed)
    {
        var fake = new RecordingMemory();
        using var root = new WebApplicationFactory<Program>();
        using var factory = root.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment(environment);
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IMemoryService>();
                services.AddSingleton<IMemoryService>(fake);
            });
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var capabilities = await client.GetFromJsonAsync<MemoryCapabilities>("/api/memory/capabilities");
        Assert.NotNull(capabilities);
        Assert.Equal(writesAllowed, capabilities.WritesAllowed);
        using var read = await client.GetAsync("/api/memory");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);

        using var create = await client.PostAsJsonAsync("/api/memory", new CreateMemoryDto
        {
            Category = "schema",
            Key = "synthetic",
            Value = "test only"
        });
        using var delete = await client.DeleteAsync("/api/memory/1");
        Assert.Equal(writesAllowed ? HttpStatusCode.Created : HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(writesAllowed ? HttpStatusCode.NoContent : HttpStatusCode.Forbidden, delete.StatusCode);
        Assert.Equal(writesAllowed ? 2 : 0, fake.MutationCalls);
    }

    private sealed class RecordingMemory : IMemoryService
    {
        public int MutationCalls { get; private set; }

        public Task<MemoryDto> CreateAsync(CreateMemoryDto dto, CancellationToken cancellationToken = default)
        {
            MutationCalls++;
            return Task.FromResult(new MemoryDto { Id = 1, Key = dto.Key, Value = dto.Value });
        }

        public Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            MutationCalls++;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<MemoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<MemoryDto>>(Array.Empty<MemoryDto>());

        public Task<IReadOnlyList<MemoryDto>> SearchAsync(string term, CancellationToken cancellationToken = default)
            => GetAllAsync(cancellationToken);
    }
}
