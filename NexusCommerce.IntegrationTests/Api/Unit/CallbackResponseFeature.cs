using Microsoft.AspNetCore.Http.Features;

namespace NexusCommerce.IntegrationTests.Api.Unit;

/// <summary>Records OnStarting callbacks so a test can fire them like the server does when the response starts.</summary>
internal sealed class CallbackResponseFeature : HttpResponseFeature
{
    private readonly List<(Func<object, Task> Callback, object State)> _starting = new();

    public override void OnStarting(Func<object, Task> callback, object state) => _starting.Add((callback, state));

    public async Task FireOnStartingAsync()
    {
        for (var i = _starting.Count - 1; i >= 0; i--)
        {
            await _starting[i].Callback(_starting[i].State);
        }
    }
}
