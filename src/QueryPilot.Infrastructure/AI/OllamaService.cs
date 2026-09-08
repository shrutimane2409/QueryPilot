using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;
using QueryPilot.Infrastructure.Options;

namespace QueryPilot.Infrastructure.AI;

/// <summary>
/// Talks to a locally-running Ollama instance (default model: llama3.2) via its
/// REST API (/api/generate). This is the default provider - no external API key,
/// no data leaving the machine.
/// </summary>
public class OllamaService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;
    private readonly ILogger<OllamaService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public OllamaService(HttpClient httpClient, IOptions<AIOptions> options, ILogger<OllamaService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value.Ollama;
        _logger = logger;
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default)
    {
        var payload = new OllamaGenerateRequest
        {
            Model = _options.Model,
            System = systemPrompt,
            Prompt = userPrompt,
            Stream = false,
            Options = new OllamaModelOptions { Temperature = _options.Temperature }
        };

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(TimeSpan.FromSeconds(_options.TimeoutSeconds));

        try
        {
            var json = JsonSerializer.Serialize(payload, JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await _httpClient.PostAsync("/api/generate", content, cts.Token);
            var body = await response.Content.ReadAsStringAsync(cts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Ollama returned {StatusCode}: {Body}", response.StatusCode, body);
                throw new AIServiceException($"Ollama request failed with status {(int)response.StatusCode}.");
            }

            var parsed = JsonSerializer.Deserialize<OllamaGenerateResponse>(body, JsonOptions);
            if (parsed is null || string.IsNullOrWhiteSpace(parsed.Response))
            {
                throw new AIServiceException("Ollama returned an empty response.");
            }

            return parsed.Response;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new AIServiceException($"Ollama did not respond within {_options.TimeoutSeconds}s. Is Ollama running and is the '{_options.Model}' model pulled?");
        }
        catch (HttpRequestException ex)
        {
            throw new AIServiceException($"Could not reach Ollama at {_httpClient.BaseAddress}. Is it running? ('ollama serve')", ex);
        }
    }

    private class OllamaGenerateRequest
    {
        public string Model { get; set; } = string.Empty;
        public string System { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public bool Stream { get; set; }
        public OllamaModelOptions? Options { get; set; }
    }

    private class OllamaModelOptions
    {
        public double Temperature { get; set; }
    }

    private class OllamaGenerateResponse
    {
        [JsonPropertyName("response")]
        public string Response { get; set; } = string.Empty;

        [JsonPropertyName("done")]
        public bool Done { get; set; }
    }
}
