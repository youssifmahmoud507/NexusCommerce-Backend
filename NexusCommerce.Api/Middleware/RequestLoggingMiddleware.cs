using System.Diagnostics;
using Microsoft.AspNetCore.Routing;
using NexusCommerce.Api.Authentication;
using NexusCommerce.Infrastructure.Diagnostics;

namespace NexusCommerce.Api.Middleware;

/// <summary>
/// One Request.Completed log event per request: method, ROUTE TEMPLATE (never the raw path with ids or tokens),
/// status, duration and the user id when authenticated. It never logs headers, bodies or query strings.
/// An exception passing through is not caught here (no throw, no swallow); it is logged as 500.
/// </summary>
public sealed class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var started = Stopwatch.GetTimestamp();
        var completed = false;

        try
        {
            await _next(context);
            completed = true;
        }
        finally
        {
            Log(context, completed, Stopwatch.GetElapsedTime(started));
        }
    }

    private void Log(HttpContext context, bool completed, TimeSpan elapsed)
    {
        var status = completed ? context.Response.StatusCode : StatusCodes.Status500InternalServerError;
        var template = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
        var userId = UserClaims.TryGetUserId(context.User, out var id) ? id.ToString() : "-";
        var level = status >= 500 ? LogLevel.Error : LogLevel.Information;

        _logger.Log(
            level,
            LogEvents.RequestCompleted,
            "HTTP {Method} {RouteTemplate} responded {StatusCode} in {DurationMs} ms. UserId={UserId}",
            context.Request.Method, template, status, (long)elapsed.TotalMilliseconds, userId);
    }
}
