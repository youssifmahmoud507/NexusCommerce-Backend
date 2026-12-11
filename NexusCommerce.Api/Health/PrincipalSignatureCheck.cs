using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Health;

namespace NexusCommerce.Api.Health;

/// <summary>Proves the package permission model is installed and each connection really is its role (plan E.9).</summary>
public sealed class PrincipalSignatureCheck(IDatabaseProbe probe, ILogger<PrincipalSignatureCheck>? logger = null) : IHealthCheck
{
    private readonly IDatabaseProbe _probe = probe;
    private readonly ILogger<PrincipalSignatureCheck> _logger = logger ?? NullLogger<PrincipalSignatureCheck>.Instance;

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

        if (problems.Count == 0)
        {
            return HealthCheckResult.Healthy("Both principals match their expected signature.");
        }

        var description = string.Join(" ", problems);
        _logger.LogError(LogEvents.HealthPrincipalSignatureFailed, "Principal signature check failed: {Problems}", description);
        return HealthCheckResult.Unhealthy(description);
    }
}
