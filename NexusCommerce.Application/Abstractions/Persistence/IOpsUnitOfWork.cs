using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Persistence;

/// <summary>Ops-principal unit of work. A service injects only the one it needs.</summary>
public interface IOpsUnitOfWork
{
    Task<Result<int>> SaveChangesAsync(CancellationToken cancellationToken);
}
