using System.Collections.Concurrent;
using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.Infrastructure.Health;

/// <summary>
/// Runs the readiness and signature query on a principal's own connection (text command, not a procedure).
/// Results are cached for 10 seconds per principal so health polling cannot hammer the database.
/// It never throws; every failure is a result with a short reason.
/// </summary>
public sealed class DatabaseProbe : IDatabaseProbe
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(10);

    private const string SignatureSql = """
        SELECT
            USER_NAME() AS UserName,
            ISNULL(HAS_PERMS_BY_NAME(N'dbo.usp_PlaceOrder', N'OBJECT', N'EXECUTE'), 0) AS CanPlaceOrder,
            ISNULL(HAS_PERMS_BY_NAME(N'dbo.usp_PrepareSettlement', N'OBJECT', N'EXECUTE'), 0) AS CanPrepareSettlement,
            ISNULL(HAS_PERMS_BY_NAME(N'dbo.usp_ClaimGuestOrder', N'OBJECT', N'EXECUTE'), 0) AS CanClaimGuestOrder,
            ISNULL(IS_MEMBER(N'db_owner'), 0) AS IsDbOwner,
            ISNULL(IS_SRVROLEMEMBER(N'sysadmin'), 0) AS IsSysAdmin;
        """;

    private sealed record CachedProbe(DateTimeOffset At, DatabaseProbeResult Result);

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<DatabaseProbe> _logger;
    private readonly ConcurrentDictionary<DbPrincipal, CachedProbe> _cache = new();

    public DatabaseProbe(IDbConnectionFactory connectionFactory, TimeProvider timeProvider, ILogger<DatabaseProbe> logger)
    {
        _connectionFactory = connectionFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<DatabaseProbeResult> ProbeAsync(DbPrincipal principal, CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();

        if (_cache.TryGetValue(principal, out var cached) && now - cached.At < CacheDuration)
        {
            return cached.Result;
        }

        var result = await RunAsync(principal, cancellationToken);

        if (!cancellationToken.IsCancellationRequested)
        {
            _cache[principal] = new CachedProbe(now, result);
        }

        return result;
    }

    private async Task<DatabaseProbeResult> RunAsync(DbPrincipal principal, CancellationToken cancellationToken)
    {
        var created = _connectionFactory.Create(principal);
        if (!created.TryGetValue(out var connection))
        {
            return Failed(principal, "The connection is not configured.");
        }

        try
        {
            // Synchronous 'using' on purpose (see ProcedureExecutor): 'await using' would put rethrow
            // code in the state machine and break the no-throw architecture rule (AR-10).
            using (connection)
            {
                await connection.OpenAsync(cancellationToken);

                using var command = connection.CreateCommand();
                command.CommandText = SignatureSql;
                command.CommandTimeout = 5;

                using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken))
                {
                    return Failed(principal, "The probe query returned no row.");
                }

                var signature = new PrincipalSignature(reader.GetString(0), Flag(reader, 1), Flag(reader, 2), Flag(reader, 3), Flag(reader, 4), Flag(reader, 5));

                return new DatabaseProbeResult(principal, true, signature, null);
            }
        }
        catch (OperationCanceledException)
        {
            return Failed(principal, "The probe was canceled.");
        }
        catch (SqlException exception)
        {
            _logger.LogWarning("Database probe for {Principal} failed with SQL error {SqlNumber}.", principal, exception.Number);
            return Failed(principal, $"The database is not reachable (SQL {exception.Number}).");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Database probe for {Principal} failed unexpectedly.", principal);
            return Failed(principal, "The probe failed unexpectedly.");
        }
    }

    private static bool Flag(SqlDataReader reader, int ordinal) =>
        Convert.ToInt32(reader.GetValue(ordinal), CultureInfo.InvariantCulture) == 1;

    private static DatabaseProbeResult Failed(DbPrincipal principal, string reason) =>
        new(principal, false, null, reason);
}
