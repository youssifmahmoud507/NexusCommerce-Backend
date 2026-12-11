using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Health;

public interface IDatabaseProbe
{
    Task<DatabaseProbeResult> ProbeAsync(DbPrincipal principal, CancellationToken cancellationToken);
}
