using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

public sealed class SqlErrorTranslator(SqlErrorCatalog catalog)
{
    private static readonly HashSet<int> PermissionNumbers = [229, 230, 297, 300];

    private static readonly HashSet<int> UnavailableNumbers = [53, 233, 4060, 18456, 10053, 10054, 10060];

    private readonly SqlErrorCatalog _catalog = catalog;

    public SqlTranslation Translate(SqlFault fault)
    {
        // 1. explicit, evidence-backed module mappings first
        if (_catalog.TryGetMapping(fault.Number, out var mapping))
        {
            return new SqlTranslation(new Error(mapping.Code, mapping.PublicMessage, mapping.Type), fault);
        }

        // 2. technical classification
        return new SqlTranslation(Classify(fault.Number), fault);
    }

    private static Error Classify(int number)
    {
        if (PermissionNumbers.Contains(number)) return DatabaseErrors.PermissionDenied;
        if (number == -2) return DatabaseErrors.Timeout;
        if (UnavailableNumbers.Contains(number)) return DatabaseErrors.Unavailable;
        if (number == RetryPolicy.DeadlockVictimNumber) return DatabaseErrors.DeadlockVictim;

        // everything else, including every unmapped number in 50000-52999, 547, 2601 and 2627
        return DatabaseErrors.Unexpected;
    }
}
