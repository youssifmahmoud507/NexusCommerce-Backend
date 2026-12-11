using System.Linq.Expressions;

namespace NexusCommerce.Application.Abstractions.Persistence;

public sealed record OrderByClause<T>(Expression<Func<T, object>> KeySelector, bool Descending);
