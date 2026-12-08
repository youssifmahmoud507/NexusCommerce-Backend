using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.UnitTests.Application;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SpecificationTests
{
    private sealed record Item(int Id, string Name);

    private sealed class ProbeSpec : Specification<Item>
    {
        public ProbeSpec(int skip, int take)
        {
            AddCriteria(i => i.Id > 1);
            AddCriteria(i => i.Name != "x");
            AddOrderBy(i => i.Id, descending: true);
            ApplyPaging(skip, take);
        }
    }

    [Fact]
    public void Criteria_AreCombinedWithAnd()
    {
        var spec = new ProbeSpec(0, 10);
        var items = new[] { new Item(1, "a"), new Item(2, "x"), new Item(3, "c") };

        var matches = items.AsQueryable().Where(spec.Criteria!).ToList();

        Assert.Equal([3], [.. matches.Select(i => i.Id)]);
    }

    [Fact]
    public void Defaults_AreNoTrackingAndOrdered()
    {
        var spec = new ProbeSpec(5, 10);

        Assert.True(spec.AsNoTracking);
        Assert.Single(spec.OrderBy);
        Assert.True(spec.OrderBy[0].Descending);
        Assert.Equal(5, spec.Skip);
        Assert.Equal(10, spec.Take);
    }

    [Fact]
    public void ApplyPaging_ClampsInvalidValues_WithoutThrowing()
    {
        var spec = new ProbeSpec(-5, 0);

        Assert.Equal(0, spec.Skip);
        Assert.Equal(1, spec.Take);
    }
}
