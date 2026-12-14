using Microsoft.AspNetCore.Diagnostics;
using Warehouse.Application.Common;
using Warehouse.Domain.Common;

namespace Warehouse.Api.ErrorHandling;

/// <summary>
/// Turns exceptions into RFC 9457 problem details, so the layers below can simply throw.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Resource not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            ConcurrencyConflictException => (StatusCodes.Status409Conflict, "Changed by another request"),
            DomainException => (StatusCodes.Status422UnprocessableEntity, "Business rule violated"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred"),
        };

        var isServerError = statusCode == StatusCodes.Status500InternalServerError;
        if (isServerError)
        {
            logger.LogError(exception, "Unhandled exception while processing {Path}", httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = statusCode;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = statusCode,
                Title = title,
                Detail = isServerError ? null : exception.Message, // Never leak internals.
            },
        });
    }
}
