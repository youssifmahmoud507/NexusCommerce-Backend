using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Errors;

/// <summary>
/// The safety net for exceptions raised by the framework or libraries (project code does not throw).
/// Canceled by an aborted request: no body, debug log. Bad HTTP request: 400-class ProblemDetails.
/// Everything else: a generic 500 Common.Unexpected with a trace id and NO exception text, in every
/// environment; the details go to the logs only.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const int ClientClosedRequest = 499;

    private static readonly Error Unexpected =
        Error.Unexpected("Common.Unexpected", "An unexpected error occurred.");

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
        if (httpContext.Response.HasStarted)
        {
            _logger.LogError(exception, "An exception occurred after the response had started.");
            return true;
        }

        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug("The request was canceled by the client.");
            httpContext.Response.StatusCode = ClientClosedRequest;
            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            _logger.LogWarning(badRequest, "A bad HTTP request was rejected.");
            var status = badRequest.StatusCode is >= 400 and < 500 ? badRequest.StatusCode : StatusCodes.Status400BadRequest;
            var error = Error.Validation("Common.ValidationFailed", "The request could not be understood.");
            await WriteAsync(httpContext, NexusProblemDetailsFactory.Create(httpContext, error, status), status, cancellationToken);
            return true;
        }

        _logger.LogError(exception, "An unhandled exception occurred. TraceId={TraceId}", NexusProblemDetailsFactory.TraceId(httpContext));
        await WriteAsync(
            httpContext,
            NexusProblemDetailsFactory.Create(httpContext, Unexpected, StatusCodes.Status500InternalServerError),
            StatusCodes.Status500InternalServerError,
            cancellationToken);
        return true;
    }

    private static async Task WriteAsync(
        HttpContext httpContext, ProblemDetails problem, int status, CancellationToken cancellationToken)
    {
        httpContext.Response.StatusCode = status;
        await httpContext.Response.WriteAsJsonAsync(
            problem, (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json", cancellationToken);
    }
}

