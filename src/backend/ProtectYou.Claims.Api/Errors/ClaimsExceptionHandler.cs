using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProtectYou.Claims.Application.Contracts;

namespace ProtectYou.Claims.Api.Errors;

public sealed class ClaimsExceptionHandler(ILogger<ClaimsExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, title, detail, type) = exception switch
        {
            ApplicationPayloadTooLargeException => (StatusCodes.Status413PayloadTooLarge, "Payload too large", exception.Message, "https://httpstatuses.com/413"),
            ApplicationValidationException => (StatusCodes.Status400BadRequest, "Request validation failed", exception.Message, "https://httpstatuses.com/400"),
            ApplicationNotFoundException => (StatusCodes.Status404NotFound, "Resource not found", exception.Message, "https://httpstatuses.com/404"),
            ApplicationConflictException => (StatusCodes.Status409Conflict, "Request conflict", exception.Message, "https://httpstatuses.com/409"),
            ApplicationConcurrencyException => (StatusCodes.Status409Conflict, "Concurrency conflict", "The resource changed during this request. Reload it and try again.", "https://httpstatuses.com/409"),
            DocumentStorageException => (StatusCodes.Status404NotFound, "Document not found", exception.Message, "https://httpstatuses.com/404"),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred", "The request could not be completed.", "https://httpstatuses.com/500")
        };

        if (status == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception for {Path}", httpContext.Request.Path);
        else
            logger.LogInformation("Request failed with {StatusCode} for {Path}: {ErrorType}", status, httpContext.Request.Path, exception.GetType().Name);

        var problem = new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
            Type = type,
            Instance = httpContext.Request.Path
        };
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null,
            contentType: "application/problem+json", cancellationToken: cancellationToken);
        return true;
    }
}
