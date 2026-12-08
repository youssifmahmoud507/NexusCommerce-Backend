using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NexusCommerce.Application.Abstractions.Diagnostics;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Persistence.Conventions;
using NexusCommerce.Infrastructure.Persistence.Interceptors;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>
/// Shared base of both contexts. No DbSet properties of business entities live here;
/// modules add IEntityTypeConfiguration classes that are discovered automatically.
/// Both contexts have the same model; the principal only decides which entities may be written.
/// </summary>
public abstract class NexusDbContextBase(DbContextOptions options, DbPrincipal principal) : DbContext(options)
{
    public DbPrincipal Principal { get; } = principal;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NexusDbContextBase).Assembly);

        // Must run after every module configuration.
        NexusModelConventions.Apply(modelBuilder.Model);
    }
}


/// <summary>Context for the nexus_app principal (connection ConnectionStrings:NexusApp).</summary>
public sealed class NexusAppDbContext(DbContextOptions<NexusAppDbContext> options) : NexusDbContextBase(options, DbPrincipal.App)
{
}

/// <summary>Context for the nexus_ops principal (connection ConnectionStrings:NexusOps).</summary>
public sealed class NexusOpsDbContext(DbContextOptions<NexusOpsDbContext> options) : NexusDbContextBase(options, DbPrincipal.Ops)
{
}

/// <summary>The one SaveChanges implementation shared by both units of work. Never throws.</summary>
internal static class EfSaveChanges
{
    public static async Task<Result<int>> SaveAsync(DbContext context, DbPrincipal principal, SqlErrorTranslator translator, ILogger logger, CancellationToken cancellationToken)
    {
        var verdict = EntityAccessGuard.CheckTracker(context.ChangeTracker, principal);
        if (!verdict.IsAllowed)
        {
            logger.LogError("A save was blocked: entity types {EntityTypes} are not writable by principal {Principal}.", string.Join(", ", verdict.Offenders), principal);
            return Result.Failure<int>(DatabaseErrors.Unexpected);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Result.Failure<int>(DatabaseErrors.Cancelled);
        }

        try
        {
            var rows = await context.SaveChangesAsync(cancellationToken);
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

    private static Result<int> FromSql(SqlException exception, SqlErrorTranslator translator, ILogger logger)
    {
        var fault = SqlFault.FromException(exception);
        var translation = translator.Translate(fault);

        logger.LogError("SaveChanges failed with {ErrorCode}. SqlNumber={SqlNumber} Severity={Severity} State={State} " + "SqlProcedure={SqlProcedure} Line={Line} SqlMessage={SqlMessage}", translation.PublicError.Code, fault.Number, fault.Severity, fault.State, fault.Procedure, fault.LineNumber, fault.Message);

        return Result.Failure<int>(translation.PublicError);
    }
}


/// <summary>App-principal unit of work. One SaveChanges per use case; no explicit transactions.</summary>
public sealed class UnitOfWork(NexusAppDbContext context, SqlErrorTranslator translator, ILogger<UnitOfWork> logger) : IUnitOfWork
{
    private readonly NexusAppDbContext _context = context;
    private readonly SqlErrorTranslator _translator = translator;
    private readonly ILogger<UnitOfWork> _logger = logger;

    public Task<Result<int>> SaveChangesAsync(CancellationToken cancellationToken) => EfSaveChanges.SaveAsync(_context, DbPrincipal.App, _translator, _logger, cancellationToken);
}

/// <summary>Ops-principal unit of work.</summary>
public sealed class OpsUnitOfWork : IOpsUnitOfWork
{
    private readonly NexusOpsDbContext _context;
    private readonly SqlErrorTranslator _translator;
    private readonly ILogger<OpsUnitOfWork> _logger;

    public OpsUnitOfWork(NexusOpsDbContext context, SqlErrorTranslator translator, ILogger<OpsUnitOfWork> logger)
    {
        _context = context;
        _translator = translator;
        _logger = logger;
    }

    public Task<Result<int>> SaveChangesAsync(CancellationToken cancellationToken) => EfSaveChanges.SaveAsync(_context, DbPrincipal.Ops, _translator, _logger, cancellationToken);
}

public static class SpecificationEvaluator
{
    /// <summary>Applies tracking, criteria, includes, ordering and paging.</summary>
    public static IQueryable<T> Apply<T>(IQueryable<T> query, ISpecification<T> specification)
        where T : class
    {
        var result = ApplyCriteria(query, specification);

        if (specification.AsNoTracking)
        {
            result = result.AsNoTracking();
        }

        foreach (var include in specification.Includes)
        {
            result = result.Include(include);
        }

        IOrderedQueryable<T>? ordered = null;
        foreach (var clause in specification.OrderBy)
        {
            if (clause.Descending)
            {
                if (clause.Descending)
                {
                    ordered = ordered is null
                ? (result.OrderByDescending(clause.KeySelector))
                : (ordered.ThenByDescending(clause.KeySelector));
                }
                else
                {
                    ordered = ordered is null
                ? (result.OrderByDescending(clause.KeySelector))
                : (ordered.ThenBy(clause.KeySelector));
                }
            }
            else
            {
                if (clause.Descending)
                {
                    ordered = ordered is null
                ? (result.OrderBy(clause.KeySelector))
                : (ordered.ThenByDescending(clause.KeySelector));
                }
                else
                {
                    ordered = ordered is null
                ? (result.OrderBy(clause.KeySelector))
                : (ordered.ThenBy(clause.KeySelector));
                }
            }
        }

        if (ordered is not null) result = ordered;
        if (specification.Skip is { } skip) result = result.Skip(skip);
        if (specification.Take is { } take) result = result.Take(take);

        return result;
    }

    /// <summary>Criteria only. Used for counting (no ordering, paging or includes).</summary>
    public static IQueryable<T> ApplyCriteria<T>(IQueryable<T> query, ISpecification<T> specification) where T : class => specification.Criteria is null ? query : query.Where(specification.Criteria);
}

/// <summary>
/// Base for specific repositories of writable aggregates. It is not registered globally:
/// each specific repository (added by its module) declares its own context and registers itself.
/// Technical read failures surface as exceptions for the global handler; saves go through the unit of work.
/// </summary>
public class EfRepository<TEntity> : IRepository<TEntity>
    where TEntity : class, IAggregateRoot
{
    protected EfRepository(DbContext context)
    {
        Context = context;
    }

    protected DbContext Context { get; }

    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    public virtual async Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        await Set.FindAsync([id], cancellationToken);

    public virtual async Task AddAsync(TEntity entity, CancellationToken cancellationToken)
    {
        await Set.AddAsync(entity, cancellationToken);
    }

    public virtual void Remove(TEntity entity) => Set.Remove(entity);

    public virtual async Task<IReadOnlyList<TEntity>> FindAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken) => await SpecificationEvaluator.Apply(Set.AsQueryable(), specification).ToListAsync(cancellationToken);

    public virtual Task<int> CountAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken) =>
        SpecificationEvaluator.ApplyCriteria(Set.AsQueryable(), specification).CountAsync(cancellationToken);
}

/// <summary>Scoped holder of the request's correlation id. The Api middleware (S-10) sets it.</summary>
public sealed class CorrelationContext : ICorrelationContext
{
    public string CorrelationId { get; set; } = string.Empty;
}

