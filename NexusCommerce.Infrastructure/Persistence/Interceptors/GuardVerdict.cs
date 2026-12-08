namespace NexusCommerce.Infrastructure.Persistence.Interceptors;

public sealed record GuardVerdict(IReadOnlyList<string> Offenders)
{
    public bool IsAllowed => Offenders.Count == 0;
}

