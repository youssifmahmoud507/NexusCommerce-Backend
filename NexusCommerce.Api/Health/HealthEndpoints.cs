using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace NexusCommerce.Api.Health;

public static class HealthEndpoints
{
    /// <summary>/health/live (process only) and /health/ready (database), both anonymous. Unhealthy is HTTP 503.</summary>
    public static IEndpointRouteBuilder MapNexusHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        var includeDetails = endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment();

        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(HealthTags.Live),
            ResponseWriter = (context, report) => HealthResponseWriter.WriteAsync(context, report, includeDetails)
        }).AllowAnonymous();

        endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = registration => registration.Tags.Contains(HealthTags.Ready),
            ResponseWriter = (context, report) => HealthResponseWriter.WriteAsync(context, report, includeDetails)
        }).AllowAnonymous();

        return endpoints;
    }
}
