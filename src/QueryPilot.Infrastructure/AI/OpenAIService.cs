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
/// Cloud fallback provider using the OpenAI Chat Completions API. Useful when a
/// local Ollama instance isn't available (e.g. constrained CI or demo environments).
/// </summary>
public class OpenAIService : IAIService
{
    private readonly HttpClient _httpClient;
    private readonly OpenAIOptions _options;
    private readonly ILogger<OpenAIService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public OpenAIService(HttpClient httpClient, IOptions<AIOptions> options, ILogger<OpenAIService> logger)
    {
        _httpClient = httpClient;
        _options = options.Value.OpenAI;
        _logger = logger;
    }

    public async Task<string> CompleteAsync(string systemPrompt, string userPrompt, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new AIServiceException("AI:OpenAI:ApiKey is not configured. Set it via appsettings or the OPENAI_API_KEY environment variable, or switch AI:Provider to 'Ollama'.");
        }

        var payload = new
        {
            model = _options.Model,
            temperature = _options.Temperature,
            messages = new object[]
            {
                new { role = "system", content = systemPrompt },
                new { role = "user", content = userPrompt }
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/chat/completions");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _options.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload, JsonOptions), Encoding.UTF8, "application/json");

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError("OpenAI returned {StatusCode}: {Body}", response.StatusCode, body);
            throw new AIServiceException($"OpenAI request failed with status {(int)response.StatusCode}.");
        }

        var parsed = JsonSerializer.Deserialize<OpenAIChatResponse>(body, JsonOptions);
        var text = parsed?.Choices?.FirstOrDefault()?.Message?.Content;

        if (string.IsNullOrWhiteSpace(text))
        {
            throw new AIServiceException("OpenAI returned an empty completion.");
        }

        return text;
    }

    private class OpenAIChatResponse
    {
        [JsonPropertyName("choices")]
        public List<OpenAIChoice>? Choices { get; set; }
    }

    private class OpenAIChoice
    {
        [JsonPropertyName("message")]
        public OpenAIMessage? Message { get; set; }
    }

    private class OpenAIMessage
    {
        [JsonPropertyName("content")]
        public string? Content { get; set; }
    }
}
