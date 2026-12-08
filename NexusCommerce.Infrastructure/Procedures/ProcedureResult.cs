using System.Diagnostics.CodeAnalysis;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>Output parameter values by name (keys start with '@', SQL NULL is null) and the optional rows.</summary>
public sealed record ProcedureResult(IReadOnlyDictionary<string, object?> Outputs, object? Rows = null)
{
    public static readonly ProcedureResult Empty = new(new Dictionary<string, object?>());

    /// <summary>True when the output exists, is not NULL and has type T.</summary>
    public bool TryGetOutput<T>(string name, [MaybeNullWhen(false)] out T value)
    {
        if (Outputs.TryGetValue(Key(name), out var raw) && raw is T typed)
        {
            value = typed;
            return true;
        }

        value = default;
        return false;
    }

    public bool HasOutput(string name) => Outputs.ContainsKey(Key(name));

    public bool TryGetRows<T>([MaybeNullWhen(false)] out T rows)
    {
        if (Rows is T typed)
        {
            rows = typed;
            return true;
        }

        rows = default;
        return false;
    }

    private static string Key(string name) => name.StartsWith('@') ? name : "@" + name;
}
