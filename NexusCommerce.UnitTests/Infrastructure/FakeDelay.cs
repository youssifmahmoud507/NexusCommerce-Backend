using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

internal sealed class FakeDelay : IDelayProvider
{
    public List<TimeSpan> Delays { get; } = new();

    public bool CancelOnDelay { get; set; }

    public Task<bool> DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        Delays.Add(delay);
        return Task.FromResult(!CancelOnDelay);
    }
}

