using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace NexusCommerce.Api.Configuration;

/// <summary>Builds the "Frontend" policy from options (plan E.10). No credentials; header tokens are used (A-01).</summary>
public sealed class FrontendCorsPolicyProvider : ICorsPolicyProvider
{
    private readonly CorsPolicy _policy;

    public FrontendCorsPolicyProvider(IOptions<CorsOptions> options)
    {
        var builder = new CorsPolicyBuilder();

        var origins = options.Value.AllowedOrigins ?? Array.Empty<string>();
        if (origins.Length > 0)
        {
            builder.WithOrigins(origins);
        }

        _policy = builder
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
            .WithHeaders("Authorization", "Content-Type", "Idempotency-Key", "X-Correlation-Id", "If-Match")
            .WithExposedHeaders("X-Correlation-Id", "Idempotent-Replayed", "Location", "ETag", "Retry-After")
            .Build();
    }

    public Task<CorsPolicy?> GetPolicyAsync(HttpContext context, string? policyName) =>
        Task.FromResult<CorsPolicy?>(policyName == CorsOptions.PolicyName ? _policy : null);
}
