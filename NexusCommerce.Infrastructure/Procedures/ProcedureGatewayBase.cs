using Microsoft.Extensions.Logging;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Base class for module gateways. It offers no way to pass a connection or a transaction.
/// Gateways build ProcedureCalls, translate @Outcome values, and contain no retry or SQL error logic.
/// </summary>
public abstract class ProcedureGatewayBase(ProcedureExecutor executor, ILogger logger, string module)
{
    private readonly ProcedureExecutor _executor = executor;
    private readonly ILogger _logger = logger;
    private readonly string _module = module;

    protected async Task<Result<ProcedureResult>> ExecuteAsync(ProcedureCall call, CancellationToken cancellationToken)
    {
        using (_logger.BeginScope(new Dictionary<string, object> { ["Module"] = _module }))
        {
            return await _executor.ExecuteAsync(call, cancellationToken);
        }
    }

    /// <summary>An @Outcome value that is not in the map is a Common.Unexpected failure, never a guess.</summary>
    protected static Result<T> MapOutcome<T>(byte outcome, IReadOnlyDictionary<byte, Result<T>> map) =>
        map.TryGetValue(outcome, out var mapped) ? mapped : Result.Failure<T>(DatabaseErrors.Unexpected);
}
