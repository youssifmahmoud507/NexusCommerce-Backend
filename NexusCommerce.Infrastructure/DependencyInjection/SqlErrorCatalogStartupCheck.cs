using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.Infrastructure.DependencyInjection;

/// <summary>
/// Stops the host cleanly (no exception) when the SQL error catalog has problems
/// (a mapping without evidence, or one number mapped to two codes).
/// </summary>
public sealed class SqlErrorCatalogStartupCheck(SqlErrorCatalog catalog, IHostApplicationLifetime lifetime, ILogger<SqlErrorCatalogStartupCheck> logger) : IHostedService
{
    private readonly SqlErrorCatalog _catalog = catalog;
    private readonly IHostApplicationLifetime _lifetime = lifetime;
    private readonly ILogger<SqlErrorCatalogStartupCheck> _logger = logger;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_catalog.IsValid)
        {
            foreach (var problem in _catalog.Problems)
            {
                _logger.LogCritical("SQL error catalog problem: {Problem}", problem);
            }

            _lifetime.StopApplication();
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
