using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SourceGrader.Api.Services.Exceptions;

namespace SourceGrader.Api.Infrastructure;

/// <summary>
/// Converts expected ServiceException failures into ProblemDetails responses
/// with the matching HTTP status. Unhandled exceptions fall through to the default 500 handling.
/// </summary>
public class ServiceExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    /// <summary>
    /// Writes a ProblemDetails response for service exceptions and returns false for anything else.
    /// </summary>
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not ServiceException)
        {
            return false;
        }

        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Not found"),
            ConflictException => (StatusCodes.Status409Conflict, "Conflict"),
            InvalidRequestException => (StatusCodes.Status400BadRequest, "Invalid request"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Forbidden"),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, "Unauthorized"),
            _ => (StatusCodes.Status500InternalServerError, "Error"),
        };

        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails { Status = status, Title = title, Detail = exception.Message },
        });
    }
}
