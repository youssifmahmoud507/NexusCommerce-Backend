using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.IntegrationTests.Infrastructure;

internal sealed class NoDelay : IDelayProvider
{
    public Task<bool> DelayAsync(TimeSpan delay, CancellationToken cancellationToken) => Task.FromResult(true);
}

