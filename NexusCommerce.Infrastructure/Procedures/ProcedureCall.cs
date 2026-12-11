using Microsoft.Data.SqlClient;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Everything the executor needs for one stored-procedure call. There is no connection or
/// transaction member by design. Retryable defaults to false.
/// </summary>
public sealed record ProcedureCall
{
    /// <summary>A constant from the gateway, never built from input.</summary>
    public required string Name { get; init; }

    public required DbPrincipal Principal { get; init; }

    /// <summary>Input and output parameters, exactly as the procedure declares them.</summary>
    public IReadOnlyList<SqlParam> Parameters { get; init; } = [];

    public ProcedureResultReader? ReadResultSet { get; init; }

    /// <summary>1..300 seconds; anything else falls back to the configured default.</summary>
    public int? CommandTimeoutSeconds { get; init; }

    /// <summary>
    /// Opt-in retry on SQL 1205 only. Needs a RetryJustification that records the inspected
    /// procedure, its single transaction, why a repeat is safe, and the evidence (plan D.8).
    /// </summary>
    public bool Retryable { get; init; }

    public string? RetryJustification { get; init; }
}


/// <summary>Reads the first result set. The returned object becomes <see cref="ProcedureResult.Rows"/>.</summary>
public delegate Task<object?> ProcedureResultReader(SqlDataReader reader, CancellationToken cancellationToken);
