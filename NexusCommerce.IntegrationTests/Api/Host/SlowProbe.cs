namespace NexusCommerce.IntegrationTests.Api.Host;

public sealed class SlowProbe
{
    public TaskCompletionSource<bool> Observed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public TaskCompletionSource<bool> Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
}
