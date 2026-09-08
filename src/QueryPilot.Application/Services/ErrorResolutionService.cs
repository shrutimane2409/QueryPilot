using System.Text.RegularExpressions;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;

namespace QueryPilot.Application.Services;

/// <summary>Diagnoses PostgreSQL error messages and proposes concrete fixes.</summary>
public class ErrorResolutionService : IErrorResolutionService
{
    private readonly IAIService _aiService;
    private readonly IDatabaseService _databaseService;
    private static readonly string PromptTemplate = QueryService.LoadPrompt("ErrorResolutionPrompt.txt");

    public ErrorResolutionService(IAIService aiService, IDatabaseService databaseService)
    {
        _aiService = aiService;
        _databaseService = databaseService;
    }

    public async Task<ErrorResolutionResponse> ExplainErrorAsync(ErrorResolutionRequest request, CancellationToken cancellationToken = default)
    {
        var schema = await _databaseService.GetSchemaDescriptionAsync(cancellationToken: cancellationToken);

        var systemPrompt = PromptTemplate
            .Replace("{{error}}", request.Error)
            .Replace("{{sql}}", request.Sql ?? "(not provided)")
            .Replace("{{schema}}", schema);

        var completion = await _aiService.CompleteAsync(systemPrompt, request.Error, cancellationToken);

        string? suggestedSql = null;
        var sqlMatch = Regex.Match(completion, @"SUGGESTED_SQL:\s*(.+)$", RegexOptions.Multiline);
        if (sqlMatch.Success)
        {
            suggestedSql = sqlMatch.Groups[1].Value.Trim();
            completion = completion[..sqlMatch.Index].TrimEnd();
        }

        var lines = completion
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        var fixes = lines.Where(l => Regex.IsMatch(l, @"^\d+[\.\)]")).ToList();
        var explanationLines = lines.Except(fixes);

        return new ErrorResolutionResponse
        {
            Explanation = string.Join(" ", explanationLines),
            SuggestedFixes = fixes,
            SuggestedSql = suggestedSql
        };
    }
}
