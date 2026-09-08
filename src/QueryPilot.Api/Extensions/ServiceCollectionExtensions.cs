using QueryPilot.Application.Interfaces;
using QueryPilot.Application.Services;

namespace QueryPilot.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<IQueryService, QueryService>();
        services.AddScoped<IExplanationService, ExplanationService>();
        services.AddScoped<IErrorResolutionService, ErrorResolutionService>();
        services.AddScoped<IMemoryService, MemoryService>();

        // Safe SQL Engine
        services.AddSingleton<ISqlSafetyValidator, SqlSafetyValidator>();
        services.AddScoped<ISafeQueryOrchestrationService, SafeQueryOrchestrationService>();

        return services;
    }

    public static IServiceCollection AddQueryPilotCors(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? new[] { "http://localhost:5173", "http://localhost:3000" };

        services.AddCors(options =>
        {
            options.AddPolicy("QueryPilotFrontend", policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        return services;
    }
}
