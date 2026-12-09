using Microsoft.Extensions.Diagnostics.HealthChecks;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Health;

namespace NexusCommerce.Api.Health;

/// <summary>Proves the package permission model is installed and each connection really is its role (plan E.9).</summary>
public sealed class PrincipalSignatureCheck : IHealthCheck
{
    private readonly IDatabaseProbe _probe;

    public PrincipalSignatureCheck(IDatabaseProbe probe)
    {
        _probe = probe;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var problems = new List<string>();

        foreach (var principal in new[] { DbPrincipal.App, DbPrincipal.Ops })
        {
            var result = await _probe.ProbeAsync(principal, cancellationToken);

            if (result.Signature is null)
            {
                problems.Add($"{principal}: no signature ({result.FailureReason}).");
                continue;
            }

            problems.AddRange(PrincipalSignatureEvaluator.Evaluate(principal, result.Signature));
        }

        return problems.Count == 0
            ? HealthCheckResult.Healthy("Both principals match their expected signature.")
            : HealthCheckResult.Unhealthy(string.Join(" ", problems));
    }
}
