using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Last line of defense for any SaveChanges that bypasses the unit of work.
/// It cannot throw (no-throw rule), so a violating save is suppressed: nothing is written,
/// 0 rows are reported, and an error is logged. The unit of work checks first and returns a failed Result.
/// </summary>
public sealed class WritableEntityInterceptor(DbPrincipal principal, ILogger<WritableEntityInterceptor> logger) : SaveChangesInterceptor
{
    private readonly DbPrincipal _principal = principal;
    private readonly ILogger<WritableEntityInterceptor> _logger = logger;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result) => Inspect(eventData.Context, result);

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default) => ValueTask.FromResult(Inspect(eventData.Context, result));

    private InterceptionResult<int> Inspect(DbContext? context, InterceptionResult<int> result)
    {
        if (context is null) return result;

        var verdict = EntityAccessGuard.CheckTracker(context.ChangeTracker, _principal);
        if (verdict.IsAllowed) return result;

        _logger.LogError("A save was suppressed: entity types {EntityTypes} are not writable by principal {Principal}.", string.Join(", ", verdict.Offenders), _principal);

        return InterceptionResult<int>.SuppressWithResult(0);
    }
}

