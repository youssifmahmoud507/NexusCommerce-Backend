using Microsoft.Extensions.Diagnostics.HealthChecks;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Health;

namespace NexusCommerce.Api.Health;

/// <summary>Both the App and the Ops connection must open and run the probe query.</summary>
public sealed class DatabaseReadinessCheck : IHealthCheck
{
    private readonly IDatabaseProbe _probe;

    public DatabaseReadinessCheck(IDatabaseProbe probe)
    {
        _probe = probe;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var app = await _probe.ProbeAsync(DbPrincipal.App, cancellationToken);
        var ops = await _probe.ProbeAsync(DbPrincipal.Ops, cancellationToken);

        var problems = new List<string>();
        if (!app.Connected) problems.Add($"App: {app.FailureReason}");
        if (!ops.Connected) problems.Add($"Ops: {ops.FailureReason}");

        return problems.Count == 0
            ? HealthCheckResult.Healthy("Both database connections are ready.")
            : HealthCheckResult.Unhealthy(string.Join(" ", problems));
    }
}
