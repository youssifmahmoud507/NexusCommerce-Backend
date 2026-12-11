using System.Linq.Expressions;

namespace NexusCommerce.Application.Abstractions.Persistence;

public interface ISpecification<T>
{
    Expression<Func<T, bool>>? Criteria { get; }

    IReadOnlyList<OrderByClause<T>> OrderBy { get; }

    /// <summary>Only for writable aggregates.</summary>
    IReadOnlyList<Expression<Func<T, object>>> Includes { get; }

    int? Skip { get; }

    int? Take { get; }

    /// <summary>Default true.</summary>
    bool AsNoTracking { get; }
}
