using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Persistence;

/// <summary>
/// Generic persistence for writable aggregates only. No IQueryable is exposed.
/// Procedure-owned aggregates (Order, Shipment, ReturnRequest, Settlement...) get no repository.
/// </summary>
public interface IRepository<TEntity> where TEntity : class, IAggregateRoot
{
    Task<TEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken);

    /// <summary>Tracking only, no I/O.</summary>
    void Remove(TEntity entity);

    Task<IReadOnlyList<TEntity>> FindAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken);

    Task<int> CountAsync(ISpecification<TEntity> specification, CancellationToken cancellationToken);
}
