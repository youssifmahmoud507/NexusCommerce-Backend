using System.Globalization;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using NexusCommerce.Api.Authentication;
using NexusCommerce.Api.Errors;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Configuration;

public static class RateLimitingConfiguration
{
    /// <summary>
    /// Registers the three named policies (plan E.10). Use them with [EnableRateLimiting("anonymous")].
    /// Behind a reverse proxy the client IP needs forwarded-headers configuration (deployment phase).
    /// </summary>
    public static IServiceCollection AddNexusRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(_ => { });

        services.AddOptions<RateLimiterOptions>()
            .Configure<IOptions<RateLimitingOptions>>((limiter, nexus) =>
            {
                var o = nexus.Value;
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

                limiter.AddPolicy(RateLimitPolicies.Anonymous, http =>
                    Fixed("ip:" + ClientKey(http), o.AnonymousPermitLimit, o.AnonymousWindowSeconds));

                limiter.AddPolicy(RateLimitPolicies.Authenticated, http =>
                    Fixed(UserKey(http), o.AuthenticatedPermitLimit, o.AuthenticatedWindowSeconds));

                limiter.AddPolicy(RateLimitPolicies.Strict, http =>
                    Fixed("strict:" + ClientKey(http), o.StrictPermitLimit, o.StrictWindowSeconds));

                limiter.OnRejected = WriteRejectedAsync;
            });

        return services;
    }

    private static RateLimitPartition<string> Fixed(string key, int permitLimit, int windowSeconds) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromSeconds(windowSeconds),
            QueueLimit = 0,
            AutoReplenishment = true
        });

    private static string ClientKey(HttpContext http) =>
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static string UserKey(HttpContext http) =>
        UserClaims.TryGetUserId(http.User, out var id) ? "user:" + id : "ip:" + ClientKey(http);

    private static async ValueTask WriteRejectedAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        var http = context.HttpContext;

        var seconds = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
            ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
            : 1;

        http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        http.Response.Headers[HeaderNames.RetryAfter] = seconds.ToString(CultureInfo.InvariantCulture);

        var error = Error.Unavailable("Common.RateLimited", "Too many requests. Please try again later.");
        await http.Response.WriteAsJsonAsync(
            NexusProblemDetailsFactory.Create(http, error, StatusCodes.Status429TooManyRequests),
            (JsonSerializerOptions?)null,
            "application/problem+json",
            cancellationToken);
    }
}
