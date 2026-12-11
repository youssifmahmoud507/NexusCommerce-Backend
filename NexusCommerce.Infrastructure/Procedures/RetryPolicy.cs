using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Opt-in, fail-safe retry (plan D.8). A call is retried only when it is marked Retryable with a
/// justification AND SQL Server raised 1205 (deadlock victim). Nothing else is ever retried:
/// not timeouts, connection failures, THROW numbers, permission errors or cancellation.
/// </summary>
public sealed class RetryPolicy(IDelayProvider delays, IOptions<DatabaseOptions> options, ILogger<RetryPolicy>? logger = null)
{
    public const int DeadlockVictimNumber = 1205;
    private const int MaxAllowedAttempts = 10;

    private readonly IDelayProvider _delays = delays;
    private readonly int _maxAttempts = Math.Clamp(options.Value.RetryMaxAttempts, 1, MaxAllowedAttempts);
    private readonly ILogger<RetryPolicy> _logger = logger ?? NullLogger<RetryPolicy>.Instance;

    /// <summary>min(250 ms, 25 ms x 2^failures). The jitter (0-25 ms) is added on top at run time.</summary>
    public static int BaseDelayMilliseconds(int failures) =>
        Math.Min(250, 25 * (1 << Math.Clamp(failures, 0, 8)));

    public async Task<ProcedureRunOutcome> RunAsync(
        ProcedureCall call,
        Func<CancellationToken, Task<AttemptResult>> attempt,
        CancellationToken cancellationToken)
    {
        if (call.Retryable && string.IsNullOrWhiteSpace(call.RetryJustification))
        {
            // A programming mistake: nothing is executed.
            return new ProcedureRunOutcome(Result.Failure<ProcedureResult>(DatabaseErrors.Unexpected), 0, null);
        }

        var attempts = 0;
        SqlFault? lastFault = null;

        while (true)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                return new ProcedureRunOutcome(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), attempts, lastFault);
            }

            attempts++;
            var result = await attempt(cancellationToken);

            if (result.Outcome.IsSuccess)
            {
                return new ProcedureRunOutcome(result.Outcome, attempts, null);
            }

            lastFault = result.Fault;

            var isDeadlock = result.Fault is { Number: DeadlockVictimNumber };
            if (!isDeadlock || !call.Retryable)
            {
                return new ProcedureRunOutcome(result.Outcome, attempts, lastFault);
            }

            if (attempts >= _maxAttempts)
            {
                return new ProcedureRunOutcome(Result.Failure<ProcedureResult>(DatabaseErrors.DeadlockExhausted), attempts, lastFault);
            }

            var delay = TimeSpan.FromMilliseconds(BaseDelayMilliseconds(attempts) + Random.Shared.Next(0, 26));

            _logger.LogWarning(
                LogEvents.ProcedureRetry,
                "Procedure {Procedure} was the deadlock victim; retrying (attempt {Attempt} of {MaxAttempts}) after {DelayMs} ms.",
                call.Name, attempts, _maxAttempts, (int)delay.TotalMilliseconds);

            var completed = await _delays.DelayAsync(delay, cancellationToken);
            if (!completed)
            {
                return new ProcedureRunOutcome(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), attempts, lastFault);
            }
        }
    }
}
