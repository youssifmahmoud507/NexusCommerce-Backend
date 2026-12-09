using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NexusCommerce.Api.Health;

/// <summary>Process only. Touches no dependency.</summary>
public sealed class LiveCheck : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(HealthCheckResult.Healthy("The process is running."));
}
