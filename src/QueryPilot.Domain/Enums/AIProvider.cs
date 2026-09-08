namespace QueryPilot.Domain.Enums;

/// <summary>
/// Supported AI backends. Kept as an enum (rather than a raw string) so the
/// AIServiceFactory can switch providers safely and exhaustively.
/// </summary>
public enum AIProvider
{
    OpenAI = 0,

    // Reserved for future providers (Anthropic, Azure OpenAI, local models, etc.)
    // Adding a new provider only requires implementing IAIService and registering
    // it in AIServiceFactory - no other layer needs to change.
}
