using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.Infrastructure.DependencyInjection;

/// <summary>Logs the Startup.OptionsValidated event once the options were accepted. Never logs connection strings.</summary>
public sealed class StartupOptionsReport(IOptions<DatabaseOptions> options, ILogger<StartupOptionsReport> logger) : IHostedService
{
    private readonly IOptions<DatabaseOptions> _options = options;
    private readonly ILogger<StartupOptionsReport> _logger = logger;

    public Task StartAsync(CancellationToken cancellationToken)
    {
        var value = _options.Value;

        _logger.LogInformation(
            LogEvents.StartupOptionsValidated,
            "Options validated. Environment={Environment} CommandTimeoutSeconds={CommandTimeoutSeconds} " +
            "ConnectTimeoutSeconds={ConnectTimeoutSeconds} RetryMaxAttempts={RetryMaxAttempts}",
            value.EnvironmentName, value.CommandTimeoutSeconds, value.ConnectTimeoutSeconds, value.RetryMaxAttempts);

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
