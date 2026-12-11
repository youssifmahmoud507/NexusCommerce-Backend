using Microsoft.Extensions.Logging;

namespace NexusCommerce.IntegrationTests.Api.Unit;

internal sealed class CapturingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, string Message, string State)> Entries { get; } = new();

    public List<EventId> Events { get; } = new();

    public List<Dictionary<string, object>> Scopes { get; } = new();

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        if (state is IEnumerable<KeyValuePair<string, object>> pairs)
        {
            Scopes.Add(pairs.ToDictionary(p => p.Key, p => p.Value));
        }

        return new Scope();
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var values = state is IEnumerable<KeyValuePair<string, object?>> pairs
            ? string.Join(";", pairs.Select(p => $"{p.Key}={p.Value}"))
            : string.Empty;
        Entries.Add((logLevel, formatter(state, exception), values));
        Events.Add(eventId);
    }

    private sealed class Scope : IDisposable
    {
        public void Dispose()
        {
        }
    }
}
