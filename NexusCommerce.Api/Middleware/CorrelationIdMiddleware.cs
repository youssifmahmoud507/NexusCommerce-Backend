using NexusCommerce.Api.Errors;
using NexusCommerce.Application.Abstractions.Diagnostics;
using NexusCommerce.Application.Abstractions.Ids;
using NexusCommerce.Infrastructure.Persistence;

namespace NexusCommerce.Api.Middleware;

/// <summary>
/// Plan E.6. A valid X-Correlation-Id is kept; otherwise a UUIDv7-based id is generated.
/// The id goes into HttpContext.Items, the scoped ICorrelationContext, the logging scope and (when the
/// response starts, so it also survives the exception handler) the response header.
/// </summary>
public sealed class CorrelationIdMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IIdGenerator _ids;
    private readonly ILogger<CorrelationIdMiddleware> _logger;

    public CorrelationIdMiddleware(RequestDelegate next, IIdGenerator ids, ILogger<CorrelationIdMiddleware> logger)
    {
        _next = next;
        _ids = ids;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[ApiContextKeys.CorrelationIdHeader].ToString();
        var id = CorrelationIdValidator.IsValid(supplied) ? supplied : _ids.NewId().ToString("N");

        context.Items[ApiContextKeys.CorrelationIdItem] = id;

        if (context.RequestServices?.GetService<ICorrelationContext>() is CorrelationContext holder)
        {
            holder.CorrelationId = id;
        }

        context.Response.OnStarting(static state =>
        {
            var (http, value) = ((HttpContext, string))state;
            http.Response.Headers[ApiContextKeys.CorrelationIdHeader] = value;
            return Task.CompletedTask;
        }, (context, id));

        using (_logger.BeginScope(new Dictionary<string, object> { ["CorrelationId"] = id }))
        {
            await _next(context);
        }
    }
}

