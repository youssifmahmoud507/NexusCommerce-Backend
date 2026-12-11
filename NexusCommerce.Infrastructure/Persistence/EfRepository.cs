using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>
/// Base for specific repositories of writable aggregates. It is not registered globally:
/// each specific repository (added by its module) declares its own context and registers itself.
/// Technical read failures surface as exceptions for the global handler; saves go through the unit of work.
/// </summary>
public class EfRepository<TEntity> : IRepository<TEntity> where TEntity : class, IAggregateRoot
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
