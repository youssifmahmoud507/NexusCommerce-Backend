using System.Data;
using System.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// The ONLY class that creates a SqlCommand for a stored procedure. Singleton.
/// It takes no connection or transaction from callers, opens a new connection per attempt
/// (Enlist=false), translates SQL errors (plan D.9), applies the opt-in retry (plan D.8),
/// honors cancellation, and logs one structured entry per call. Parameter values and SQL Server error
/// message text are never logged (SEC-M01-004); the fault number, severity, state, procedure and line are.
/// It never throws: every problem comes back as a failed Result.
/// </summary>
public sealed class ProcedureExecutor
{
    private const int MaxNameLength = 256;

    private readonly IDbConnectionFactory _connectionFactory;
    private readonly SqlErrorTranslator _translator;
    private readonly RetryPolicy _retryPolicy;
    private readonly int _defaultCommandTimeoutSeconds;
    private readonly ILogger<ProcedureExecutor> _logger;

    public ProcedureExecutor(
        IDbConnectionFactory connectionFactory,
        SqlErrorTranslator translator,
        RetryPolicy retryPolicy,
        IOptions<DatabaseOptions> options,
        ILogger<ProcedureExecutor> logger)
    {
        _connectionFactory = connectionFactory;
        _translator = translator;
        _retryPolicy = retryPolicy;
        _defaultCommandTimeoutSeconds = options.Value.CommandTimeoutSeconds;
        _logger = logger;
    }

    public async Task<Result<ProcedureResult>> ExecuteAsync(ProcedureCall call, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();

        if (!IsSafeProcedureName(call.Name))
        {
            _logger.LogError(LogEvents.ProcedureFailed, "Rejected a procedure call with an invalid name.");
            return Result.Failure<ProcedureResult>(DatabaseErrors.Unexpected);
        }

        // A canceled token is honored before any connection is created.
        if (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("Procedure {Procedure} was not started: the request was canceled.", call.Name);
            return Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled);
        }

        var run = await _retryPolicy.RunAsync(call, ct => ExecuteOnceAsync(call, ct), cancellationToken);

        LogOutcome(call, run, Stopwatch.GetElapsedTime(started));
        return run.Outcome;
    }

    /// <summary>
    /// One attempt on a new connection, without retry. Public so that the retry integration test
    /// (DB-12) can inject a 1205 around a real call; production code uses <see cref="ExecuteAsync"/>.
    /// </summary>
    public async Task<AttemptResult> ExecuteOnceAsync(ProcedureCall call, CancellationToken cancellationToken)
    {
        var created = _connectionFactory.Create(call.Principal);
        if (!created.TryGetValue(out var connection))
        {
            return new AttemptResult(Result.Failure<ProcedureResult>(created.Error), null);
        }

        try
        {
            // Synchronous 'using' on purpose. An 'await using' (or any await inside a finally) makes the
            // compiler generate rethrow code inside the async state machine, which the no-throw
            // architecture rule (AR-10) forbids. Disposing a pooled connection, command or reader is cheap.
            using (connection)
            {
                await connection.OpenAsync(cancellationToken);

                using var command = connection.CreateCommand();
                command.CommandType = CommandType.StoredProcedure;
                command.CommandText = call.Name;
                command.CommandTimeout = call.CommandTimeoutSeconds is >= 1 and <= 300
                    ? call.CommandTimeoutSeconds.Value
                    : _defaultCommandTimeoutSeconds;

                var parameters = call.Parameters.Select(p => p.ToSqlParameter()).ToArray();
                command.Parameters.AddRange(parameters);

                object? rows = null;
                if (call.ReadResultSet is null)
                {
                    await command.ExecuteNonQueryAsync(cancellationToken);
                }
                else
                {
                    using var reader = await command.ExecuteReaderAsync(cancellationToken);
                    rows = await call.ReadResultSet(reader, cancellationToken);
                } // the reader is closed here, so output parameters are now populated

                var outputs = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                foreach (var parameter in parameters)
                {
                    if (parameter.Direction == ParameterDirection.Output)
                    {
                        outputs[parameter.ParameterName] = parameter.Value is DBNull ? null : parameter.Value;
                    }
                }

                return new AttemptResult(Result.Success(new ProcedureResult(outputs, rows)), null);
            }
        }
        catch (OperationCanceledException)
        {
            return new AttemptResult(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), null);
        }
        catch (SqlException exception)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new AttemptResult(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), null);
            }

            var fault = SqlFault.FromException(exception);
            var translation = _translator.Translate(fault);
            return new AttemptResult(Result.Failure<ProcedureResult>(translation.PublicError), fault);
        }
        catch (Exception exception)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new AttemptResult(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), null);
            }

            _logger.LogError(exception, "Unexpected failure while executing procedure {Procedure}.", call.Name);
            return new AttemptResult(Result.Failure<ProcedureResult>(DatabaseErrors.Unexpected), null);
        }
    }

    internal void LogOutcome(ProcedureCall call, ProcedureRunOutcome run, TimeSpan elapsed)
    {
        var durationMs = (long)elapsed.TotalMilliseconds;

        if (run.Outcome.TryGetValue(out var result))
        {
            var outcome = result.TryGetOutput<byte>("@Outcome", out var code) ? $"Outcome={code}" : string.Empty;
            _logger.LogInformation(
                LogEvents.ProcedureExecuted,
                "Procedure {Procedure} succeeded for {Principal} in {Attempts} attempt(s), {DurationMs} ms. {OutcomeSummary}",
                call.Name, call.Principal, run.Attempts, durationMs, outcome);
            return;
        }

        var error = run.Outcome.Error;
        var level = error.Code == DatabaseErrors.Cancelled.Code
            ? LogLevel.Debug
            : error.Type switch
            {
                ErrorType.Unexpected => LogLevel.Error,
                ErrorType.Unavailable => LogLevel.Warning,
                _ => LogLevel.Information
            };

        _logger.Log(
            level,
            LogEvents.ProcedureFailed,
            "Procedure {Procedure} failed for {Principal} with {ErrorCode} in {Attempts} attempt(s), {DurationMs} ms. " +
            "SqlNumber={SqlNumber} Severity={Severity} State={State} SqlProcedure={SqlProcedure} Line={Line}",
            call.Name, call.Principal, error.Code, run.Attempts, durationMs,
            run.LastFault?.Number, run.LastFault?.Severity, run.LastFault?.State,
            run.LastFault?.Procedure, run.LastFault?.LineNumber);
    }

    /// <summary>Letters, digits, '_' and '.' only. Procedure names are constants, never input.</summary>
    private static bool IsSafeProcedureName(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > MaxNameLength) return false;

        foreach (var c in name)
        {
            var allowed = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                          (c >= '0' && c <= '9') || c == '_' || c == '.';
            if (!allowed) return false;
        }

        return true;
    }
}
