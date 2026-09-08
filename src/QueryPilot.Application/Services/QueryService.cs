using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;

namespace QueryPilot.Application.Services;

/// <summary>
/// Turns a natural language prompt into SQL: pulls schema + memory context,
/// builds the prompt, calls the AI, and post-processes the raw completion.
/// Does NOT execute the SQL - that is the job of ISqlSafetyValidator + IQueryExecutionService.
/// </summary>
public class QueryService : IQueryService
{
    private readonly IAIService _aiService;
    private readonly IDatabaseService _databaseService;
    private readonly IMemoryService _memoryService;
    private readonly ILogger<QueryService> _logger;

    private static readonly string SqlGenerationPromptTemplate = LoadPrompt("SqlGenerationPrompt.txt");

    public QueryService(
        IAIService aiService,
        IDatabaseService databaseService,
        IMemoryService memoryService,
        ILogger<QueryService> logger)
    {
        _aiService = aiService;
        _databaseService = databaseService;
        _memoryService = memoryService;
        _logger = logger;
    }

    public async Task<QueryResponse> GenerateSqlAsync(QueryRequest request, CancellationToken cancellationToken = default)
    {
        var schema = await _databaseService.GetSchemaDescriptionAsync(request.Tables, cancellationToken);
        var memoryEntries = await _memoryService.GetAllAsync(cancellationToken);
        var memoryContext = FormatMemory(memoryEntries);

        var systemPrompt = SqlGenerationPromptTemplate
            .Replace("{{schema}}", schema)
            .Replace("{{memory}}", memoryContext);

        _logger.LogInformation("Generating SQL for prompt: {Prompt}", request.Prompt);

        var completion = await _aiService.CompleteAsync(systemPrompt, request.Prompt, cancellationToken);
        var sql = StripCodeFences(completion).Trim();

        if (sql.StartsWith("-- ERROR:", StringComparison.OrdinalIgnoreCase))
        {
            throw new QueryPilotException(sql[9..].Trim());
        }

        return new QueryResponse
        {
            Sql = sql,
            Warning = string.IsNullOrWhiteSpace(schema) || schema.Contains("(no schema available)")
                ? "No schema context was available; the query may not match your actual tables."
                : null
        };
    }

    internal static string FormatMemory(IReadOnlyList<MemoryDto> entries)
    {
        if (entries.Count == 0)
        {
            return "(no stored memory)";
        }

        return string.Join(
            Environment.NewLine,
            entries.Select(e => $"[{e.Category}] {e.Key}: {e.Value}" + (string.IsNullOrWhiteSpace(e.Notes) ? "" : $" ({e.Notes})")));
    }

    internal static string StripCodeFences(string text)
    {
        var trimmed = text.Trim();
        if (trimmed.StartsWith("```"))
        {
            var withoutOpening = Regex.Replace(trimmed, @"^```[a-zA-Z]*\n", "");
            trimmed = withoutOpening.EndsWith("```")
                ? withoutOpening[..^3]
                : withoutOpening;
        }
        return trimmed.Trim();
    }

    internal static string LoadPrompt(string fileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Prompts", fileName);
        return File.Exists(path)
            ? File.ReadAllText(path)
            : throw new FileNotFoundException($"Prompt template not found: {fileName}", path);
    }
}
