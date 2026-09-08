namespace QueryPilot.Domain.Exceptions;

/// <summary>
/// Base exception type for all domain/application errors raised by QueryPilot.
/// Caught centrally by ExceptionHandlingMiddleware and mapped to an HTTP response.
/// </summary>
public class QueryPilotException : Exception
{
    public int StatusCode { get; }

    public QueryPilotException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }

    public QueryPilotException(string message, Exception innerException, int statusCode = 400)
        : base(message, innerException)
    {
        StatusCode = statusCode;
    }
}

/// <summary>Thrown when a requested memory entry (or other resource) cannot be found.</summary>
public class NotFoundException : QueryPilotException
{
    public NotFoundException(string message) : base(message, statusCode: 404)
    {
    }
}

/// <summary>Thrown when the underlying AI provider fails or returns an unusable response.</summary>
public class AIServiceException : QueryPilotException
{
    public AIServiceException(string message, Exception? innerException = null)
        : base(message, innerException ?? new Exception(message), statusCode: 502)
    {
    }
}

/// <summary>Thrown when a SQL statement fails safety validation and execution is refused.</summary>
public class UnsafeSqlException : QueryPilotException
{
    public IReadOnlyList<string> Reasons { get; }

    public UnsafeSqlException(IReadOnlyList<string> reasons)
        : base("The generated SQL was blocked by the safety validator: " + string.Join("; ", reasons), statusCode: 403)
    {
        Reasons = reasons;
    }
}
