using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QueryPilot.Application.Interfaces;
using QueryPilot.Infrastructure.AI;
using QueryPilot.Infrastructure.Database;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.DependencyInjection;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<AIOptions>(configuration.GetSection(AIOptions.SectionName));
        services.Configure<DatabaseOptions>(configuration.GetSection(DatabaseOptions.SectionName));

        // --- Database ---
        services.AddSingleton<IPostgreSqlConnectionFactory, PostgreSqlConnectionFactory>();
        services.AddScoped<IDatabaseService, DatabaseService>();
        services.AddScoped<IQueryExecutionService, QueryRepository>();
        services.AddScoped<IMemoryRepository, MemoryRepository>();

        // --- AI providers: both are registered; AIServiceFactory picks one at runtime ---
        var ollamaBaseUrl = configuration[$"{AIOptions.SectionName}:Ollama:BaseUrl"] ?? "http://localhost:11434";

        services.AddHttpClient<OllamaService>(client =>
        {
            client.BaseAddress = new Uri(ollamaBaseUrl);
        });

        services.AddHttpClient<OpenAIService>();

        services.AddScoped<AIServiceFactory>();
        services.AddScoped<IAIService>(sp => sp.GetRequiredService<AIServiceFactory>().Create());

        return services;
    }
}
