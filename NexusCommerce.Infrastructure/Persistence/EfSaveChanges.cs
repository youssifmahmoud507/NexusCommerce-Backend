using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Persistence.Interceptors;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>The one SaveChanges implementation shared by both units of work. Never throws.</summary>
internal static class EfSaveChanges
{
    public static async Task<Result<int>> SaveAsync(DbContext context, DbPrincipal principal, SqlErrorTranslator translator, ILogger logger, CancellationToken cancellationToken)
    {
        var verdict = EntityAccessGuard.CheckTracker(context.ChangeTracker, principal);
        if (!verdict.IsAllowed)
        {
            logger.LogError(
                "A save was blocked: entity types {EntityTypes} are not writable by principal {Principal}.",
                string.Join(", ", verdict.Offenders), principal);
            return Result.Failure<int>(DatabaseErrors.Unexpected);
        }

        var nonUtc = UtcKindGuard.Check(context.ChangeTracker);
        if (nonUtc.Count > 0)
        {
            logger.LogError(
                "A save was blocked: these values are not UTC: {Values}. Normalize with UtcTime.Normalize before saving.",
                string.Join(", ", nonUtc));
            return Result.Failure<int>(DatabaseErrors.Unexpected);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Result.Failure<int>(DatabaseErrors.Cancelled);
        }

        try
        {
            var rows = await context.SaveChangesAsync(cancellationToken);

            // F-02: a save that the interceptor suppressed must not look like a success.
            if (context is NexusDbContextBase nexus)
            {
                var blocked = nexus.TakeBlockedSave();
                if (blocked.Count > 0)
                {
                    logger.LogError(
                        "The save was suppressed by the write guard for entity types {EntityTypes}.",
                        string.Join(", ", blocked));
                    return Result.Failure<int>(DatabaseErrors.Unexpected);
                }
            }

            return Result.Success(rows);
        }
        catch (OperationCanceledException)
        {
            return Result.Failure<int>(DatabaseErrors.Cancelled);
        }
        catch (DbUpdateConcurrencyException)
        {
            logger.LogWarning("A concurrency conflict occurred while saving for principal {Principal}.", principal);
            return Result.Failure<int>(DatabaseErrors.ConcurrencyConflict);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException sqlException)
        {
            return FromSql(sqlException, translator, logger);
        }
        catch (DbUpdateException exception)
        {
            logger.LogError(exception, "An unexpected database update error occurred.");
            return Result.Failure<int>(DatabaseErrors.Unexpected);
        }
        catch (SqlException sqlException)
        {
            return FromSql(sqlException, translator, logger);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "An unexpected error occurred while saving changes.");
            return Result.Failure<int>(DatabaseErrors.Unexpected);
        }
    }

    private static Result<int> FromSql(SqlException exception, SqlErrorTranslator translator, ILogger logger) =>
        FromFault(SqlFault.FromException(exception), translator, logger);

    /// <summary>
    /// SEC-M01-004: the SQL Server message text is deliberately NOT logged. It can embed data values
    /// (duplicate-key and conversion errors include the offending value). Number, severity, state,
    /// procedure and line identify the fault without leaking data.
    /// </summary>
    internal static Result<int> FromFault(SqlFault fault, SqlErrorTranslator translator, ILogger logger)
    {
        var translation = translator.Translate(fault);

        logger.LogError(
            "SaveChanges failed with {ErrorCode}. SqlNumber={SqlNumber} Severity={Severity} State={State} " +
            "SqlProcedure={SqlProcedure} Line={Line}",
            translation.PublicError.Code, fault.Number, fault.Severity, fault.State,
            fault.Procedure, fault.LineNumber);

        return Result.Failure<int>(translation.PublicError);
    }
}
