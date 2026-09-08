using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.AI;

/// <summary>
/// Resolves the configured <see cref="IAIService"/> implementation at request time.
/// Both providers are still registered normally in DI (each with its own named
/// HttpClient); this factory just picks between them based on AI:Provider, which
/// keeps Program.cs / the DI extensions free of provider-specific branching.
/// </summary>
public class AIServiceFactory
{
    private readonly IServiceProvider _serviceProvider;
    private readonly AIOptions _options;

    public AIServiceFactory(IServiceProvider serviceProvider, IOptions<AIOptions> options)
    {
        _serviceProvider = serviceProvider;
        _options = options.Value;
    }

    public IAIService Create()
    {
        return _options.Provider.Trim().ToLowerInvariant() switch
        {
            "ollama" => _serviceProvider.GetRequiredService<OllamaService>(),
            "openai" => _serviceProvider.GetRequiredService<OpenAIService>(),
            _ => throw new QueryPilotException($"Unknown AI provider '{_options.Provider}'. Valid values: Ollama, OpenAI.")
        };
    }
}
