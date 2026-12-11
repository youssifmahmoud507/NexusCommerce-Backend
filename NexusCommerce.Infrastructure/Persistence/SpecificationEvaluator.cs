using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Persistence;

public static class SpecificationEvaluator
{
    /// <summary>Applies tracking, criteria, includes, ordering and paging.</summary>
    public static IQueryable<T> Apply<T>(IQueryable<T> query, ISpecification<T> specification) where T : class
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
            if (ordered is null)
            {
                ordered = clause.Descending ? result.OrderByDescending(clause.KeySelector) : result.OrderBy(clause.KeySelector);
            }
            else
            {
                ordered = clause.Descending ? ordered.ThenByDescending(clause.KeySelector) : ordered.ThenBy(clause.KeySelector);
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
