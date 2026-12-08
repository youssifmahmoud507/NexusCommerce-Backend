namespace NexusCommerce.Infrastructure.Procedures;

public interface IDelayProvider
{
    /// <returns>true when the delay completed; false when it was canceled.</returns>
    Task<bool> DelayAsync(TimeSpan delay, CancellationToken cancellationToken);
}
