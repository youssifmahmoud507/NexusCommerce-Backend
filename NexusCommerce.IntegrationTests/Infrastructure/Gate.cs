namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>A barrier for deterministic interleaving. Every wait is bounded (no unbounded waits).</summary>
public sealed class Gate
{
    private readonly TaskCompletionSource _tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public void Open() => _tcs.TrySetResult();

    public bool IsOpen => _tcs.Task.IsCompleted;

    public async Task<bool> WaitAsync(TimeSpan timeout)
    {
        var finished = await Task.WhenAny(_tcs.Task, Task.Delay(timeout));
        return finished == _tcs.Task;
    }
}

