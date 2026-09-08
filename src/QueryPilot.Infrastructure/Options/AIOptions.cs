namespace QueryPilot.Infrastructure.Options;

/// <summary>Root "AI" section of appsettings.json - picks and configures the active provider.</summary>
public class AIOptions
{
    public const string SectionName = "AI";

    /// <summary>"Ollama" or "OpenAI". Case-insensitive.</summary>
    public string Provider { get; set; } = "Ollama";

    public OllamaOptions Ollama { get; set; } = new();

    public OpenAIOptions OpenAI { get; set; } = new();
}

public class OllamaOptions
{
    public string BaseUrl { get; set; } = "http://localhost:11434";

    /// <summary>e.g. "llama3.2".</summary>
    public string Model { get; set; } = "llama3.2";

    public double Temperature { get; set; } = 0.1;

    public int TimeoutSeconds { get; set; } = 60;
}

public class OpenAIOptions
{
    public string ApiKey { get; set; } = string.Empty;

    public string Model { get; set; } = "gpt-4o-mini";

    public double Temperature { get; set; } = 0.1;
}
