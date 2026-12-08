using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SpecificationEvaluatorTests
{
    public sealed record Item(int Id, string Group, bool Active);

    private static readonly Item[] Data =
    {
        new(1, "b", true), new(2, "a", true), new(3, "b", false),
        new(4, "a", true), new(5, "c", true), new(6, "a", false)
    };

    private sealed class Spec : Specification<Item>
    {
        public Spec(Action<Spec> configure) => configure(this);
        public void Where(System.Linq.Expressions.Expression<Func<Item, bool>> c) => AddCriteria(c);
        public void Order(System.Linq.Expressions.Expression<Func<Item, object>> k, bool desc = false) => AddOrderBy(k, desc);
        public void Page(int skip, int take) => ApplyPaging(skip, take);
    }

    private static int[] Run(Spec spec) =>
        SpecificationEvaluator.Apply(Data.AsQueryable(), spec).Select(i => i.Id).ToArray();

    // U-24
    [Fact]
    public void Criteria_FiltersRows() =>
        Assert.Equal(new[] { 1, 2, 4, 5 }, Run(new Spec(s => s.Where(i => i.Active))));

    [Fact]
    public void Criteria_CombinedWithAnd() =>
        Assert.Equal(new[] { 2, 4 }, Run(new Spec(s => { s.Where(i => i.Active); s.Where(i => i.Group == "a"); })));

    [Fact]
    public void OrderAscending() =>
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, Run(new Spec(s => s.Order(i => i.Id))));

    [Fact]
    public void OrderDescending() =>
        Assert.Equal(new[] { 6, 5, 4, 3, 2, 1 }, Run(new Spec(s => s.Order(i => i.Id, true))));

    [Fact]
    public void MultipleOrdering_UsesThenBy() =>
        Assert.Equal(new[] { 6, 4, 2, 3, 1, 5 },
            Run(new Spec(s => { s.Order(i => i.Group); s.Order(i => i.Id, true); })));

    [Fact]
    public void SkipAndTake_PageTheOrderedRows() =>
        Assert.Equal(new[] { 3, 4 }, Run(new Spec(s => { s.Order(i => i.Id); s.Page(2, 2); })));

    [Fact]
    public void Paging_PastTheEnd_IsEmpty() =>
        Assert.Empty(Run(new Spec(s => { s.Order(i => i.Id); s.Page(100, 10); })));

    [Fact]
    public void NoCriteria_ReturnsAllRows() =>
        Assert.Equal(6, Run(new Spec(_ => { })).Length);

    [Fact]
    public void ApplyCriteria_IgnoresOrderingAndPaging()
    {
        var spec = new Spec(s => { s.Where(i => i.Active); s.Order(i => i.Id, true); s.Page(1, 1); });

        var count = SpecificationEvaluator.ApplyCriteria(Data.AsQueryable(), spec).Count();

        Assert.Equal(4, count);
    }
}



