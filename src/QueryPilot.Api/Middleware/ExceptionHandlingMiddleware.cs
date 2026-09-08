using System.Net;
using System.Text.Json;
using QueryPilot.Domain.Exceptions;

namespace QueryPilot.Api.Middleware;

/// <summary>
/// Central exception handler. Maps QueryPilotException (and its subclasses like
/// UnsafeSqlException, NotFoundException, AIServiceException) to the right HTTP
/// status code and a consistent JSON error shape; anything unexpected becomes a 500
/// without leaking internal details to the client.
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (UnsafeSqlException ex)
        {
            await WriteErrorAsync(context, ex.StatusCode, "unsafe_sql", ex.Message, new { reasons = ex.Reasons });
        }
        catch (QueryPilotException ex)
        {
            await WriteErrorAsync(context, ex.StatusCode, "query_pilot_error", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception processing {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorAsync(context, (int)HttpStatusCode.InternalServerError, "internal_error", "An unexpected error occurred.");
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string code, string message, object? details = null)
    {
        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var payload = new
        {
            error = code,
            message,
            details
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
