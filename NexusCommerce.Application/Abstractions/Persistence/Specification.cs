using System.Linq.Expressions;

namespace NexusCommerce.Application.Abstractions.Persistence;

public abstract class Specification<T> : ISpecification<T>
{
    private readonly List<OrderByClause<T>> _orderBy = [];
    private readonly List<Expression<Func<T, object>>> _includes = [];
    private Expression<Func<T, bool>>? _criteria;

    public Expression<Func<T, bool>>? Criteria => _criteria;

    public IReadOnlyList<OrderByClause<T>> OrderBy => _orderBy;

    public IReadOnlyList<Expression<Func<T, object>>> Includes => _includes;

    public int? Skip { get; private set; }

    public int? Take { get; private set; }

    public bool AsNoTracking { get; private set; } = true;

    /// <summary>Adds a filter. Several calls are combined with AND.</summary>
    protected void AddCriteria(Expression<Func<T, bool>> criteria)
    {
        _criteria = _criteria is null ? criteria : And(_criteria, criteria);
    }

    protected void AddOrderBy(Expression<Func<T, object>> keySelector, bool descending = false) =>
        _orderBy.Add(new OrderByClause<T>(keySelector, descending));

    protected void AddInclude(Expression<Func<T, object>> include) => _includes.Add(include);

    /// <summary>Out-of-range values are clamped (skip &gt;= 0, take &gt;= 1) instead of throwing.</summary>
    protected void ApplyPaging(int skip, int take)
    {
        Skip = skip < 0 ? 0 : skip;
        Take = take < 1 ? 1 : take;
    }

    /// <summary>For specifications that load aggregates to modify them.</summary>
    protected void UseTracking() => AsNoTracking = false;

    private static Expression<Func<T, bool>> And(Expression<Func<T, bool>> left, Expression<Func<T, bool>> right)
    {
        var parameter = Expression.Parameter(typeof(T), "x");
        var leftBody = new ParameterReplacer(left.Parameters[0], parameter).Visit(left.Body);
        var rightBody = new ParameterReplacer(right.Parameters[0], parameter).Visit(right.Body);
        return Expression.Lambda<Func<T, bool>>(Expression.AndAlso(leftBody, rightBody), parameter);
    }

    private sealed class ParameterReplacer(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    {
        private readonly ParameterExpression _from = from;
        private readonly ParameterExpression _to = to;

        protected override Expression VisitParameter(ParameterExpression node) => node == _from ? _to : base.VisitParameter(node);
    }
}
