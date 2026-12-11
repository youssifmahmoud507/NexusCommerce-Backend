using System;
using System.Collections.Generic;
using System.Text;
using Azure.Core;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Health;

namespace NexusCommerce.IntegrationTests.Infrastructure;

internal sealed class FakeDatabaseProbe : IDatabaseProbe
{
    private int _calls;

    public int Calls => _calls;

    public Func<DbPrincipal, DatabaseProbeResult>? Override { get; set; }

    public Task<DatabaseProbeResult> ProbeAsync(DbPrincipal principal, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _calls);
        return Task.FromResult(Override?.Invoke(principal) ?? Healthy(principal));
    }

    public static DatabaseProbeResult Healthy(DbPrincipal principal) => new(
        principal, true,
        principal == DbPrincipal.App
            ? new PrincipalSignature("nexus_app_user", true, false, true, false, false)
            : new PrincipalSignature("nexus_ops_user", true, true, false, false, false),
        null);

    public static DatabaseProbeResult Down(DbPrincipal principal) =>
        new(principal, false, null, "The database is not reachable (SQL 53).");
}

