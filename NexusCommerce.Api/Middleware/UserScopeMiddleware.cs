using NexusCommerce.Api.Authentication;

namespace NexusCommerce.Api.Middleware;

/// <summary>
/// Opens the UserId logging scope (plan E.6). It runs after authentication, so the user is known;
/// the correlation id scope is opened earlier by CorrelationIdMiddleware. Anonymous requests get no UserId scope.
/// </summary>
public sealed class UserScopeMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<UserScopeMiddleware> _logger;

    public UserScopeMiddleware(RequestDelegate next, ILogger<UserScopeMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!UserClaims.TryGetUserId(context.User, out var userId))
        {
            await _next(context);
            return;
        }

        using (_logger.BeginScope(new Dictionary<string, object> { ["UserId"] = userId }))
        {
            await _next(context);
        }
    }
}
