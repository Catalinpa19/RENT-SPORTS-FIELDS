
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace SportBook.Api.Exceptions;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            ArgumentException => (
                StatusCodes.Status400BadRequest,
                "Invalid request",
                "The provided data is invalid."),

            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Resource not found",
                "The requested resource was not found."),

            UnauthorizedAccessException => (
                StatusCodes.Status403Forbidden,
                "Access denied",
                "You are not allowed to perform this operation."),

            DbUpdateException => (
                StatusCodes.Status409Conflict,
                "Database conflict",
                "The operation conflicts with the current database state."),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Unexpected error",
                "The server could not complete the request.")
        };

        if (statusCode >= 500)
            _logger.LogError(exception, "Unhandled exception.");
        else
            _logger.LogWarning(exception, "Request exception.");

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail
        };

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            cancellationToken);

        return true;
    }
}
