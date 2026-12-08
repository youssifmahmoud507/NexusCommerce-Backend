using Microsoft.Extensions.Options;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Opt-in, fail-safe retry (plan D.8). A call is retried only when it is marked Retryable with a
/// justification AND SQL Server raised 1205 (deadlock victim). Nothing else is ever retried:
/// not timeouts, connection failures, THROW numbers, permission errors or cancellation.
/// </summary>
public sealed class RetryPolicy
{
    public const int DeadlockVictimNumber = 1205;

    private readonly IDelayProvider _delays;
    private readonly int _maxAttempts;

    public RetryPolicy(IDelayProvider delays, IOptions<DatabaseOptions> options)
    {
        _delays = delays;
        var configured = options.Value.RetryMaxAttempts;
        if (configured > 10)
        {
            _maxAttempts = configured < 1 ? 1 : 10;
        }
        else
        {
            _maxAttempts = configured < 1 ? 1 : configured;
        }
    }

    /// <summary>min(250 ms, 25 ms x 2^failures). The jitter (0-25 ms) is added on top at run time.</summary>
    public static int BaseDelayMilliseconds(int failures)
    {
        int exponent;
        if (failures > 8)
        {
            exponent = failures < 0 ? 0 : 8;
        }
        else
        {
            exponent = failures < 0 ? 0 : failures;
        }

        return Math.Min(250, 25 * (1 << exponent));
    }

    public async Task<ProcedureRunOutcome> RunAsync(ProcedureCall call, Func<CancellationToken, Task<AttemptResult>> attempt, CancellationToken cancellationToken)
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
            var completed = await _delays.DelayAsync(delay, cancellationToken);
            if (!completed)
            {
                return new ProcedureRunOutcome(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), attempts, lastFault);
            }
        }
    }
}
