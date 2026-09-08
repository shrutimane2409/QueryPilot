using System.Text.RegularExpressions;
using QueryPilot.Application.DTOs;
using QueryPilot.Application.Interfaces;
using QueryPilot.Domain.Exceptions;

namespace QueryPilot.Application.Services;

/// <summary>Explains an existing SQL query in plain English using the configured AI backend.</summary>
public class ExplanationService : IExplanationService
{
    private readonly IAIService _aiService;
    private static readonly string PromptTemplate = QueryService.LoadPrompt("QueryExplanationPrompt.txt");

    public ExplanationService(IAIService aiService)
    {
        _aiService = aiService;
    }

    public async Task<ExplanationResponse> ExplainSqlAsync(ExplanationRequest request, CancellationToken cancellationToken = default)
    {
        var systemPrompt = PromptTemplate.Replace("{{sql}}", request.Sql);

        var completion = await _aiService.CompleteAsync(systemPrompt, request.Sql, cancellationToken);
        var lines = completion
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();

        if (lines.Count == 0)
        {
            throw new AIServiceException("The AI returned an empty explanation.");
        }

        var summary = lines[0];
        var steps = lines.Skip(1).Where(l => Regex.IsMatch(l, @"^\d+[\.\)]")).ToList();

        if (steps.Count == 0 && lines.Count > 1)
        {
            steps = lines.Skip(1).ToList();
        }

        return new ExplanationResponse { Summary = summary, Steps = steps };
    }
}
