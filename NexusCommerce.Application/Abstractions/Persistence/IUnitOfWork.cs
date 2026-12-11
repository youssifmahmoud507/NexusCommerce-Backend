using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Persistence;

/// <summary>
/// App-principal unit of work. Technical and concurrency failures come back as a failed Result,
/// never as an exception (this replaces the plan's throwing SaveChangesAsync + TrySaveAsync pair).
/// </summary>
public interface IUnitOfWork
{
    /// <returns>Success with the number of rows affected, or a failure.</returns>
    Task<Result<int>> SaveChangesAsync(CancellationToken cancellationToken);
}
