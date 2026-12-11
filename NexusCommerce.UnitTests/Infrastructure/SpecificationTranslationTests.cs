using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SpecificationTranslationTests
{
    public sealed class Priced
    {
        public Guid Id { get; set; }
        public decimal Price { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    private sealed class QueryContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) =>
            optionsBuilder.UseSqlServer("Server=.;Database=Probe;Connect Timeout=1");

        protected override void OnModelCreating(ModelBuilder modelBuilder) =>
            modelBuilder.Entity<Priced>(e =>
            {
                e.ToTable("Priced");
                e.HasKey(x => x.Id);
                e.Property(x => x.Price).HasPrecision(18, 2);
            });
    }

    private sealed class PagedSpec : Specification<Priced>
    {
        public PagedSpec()
        {
            AddCriteria(x => x.Price > 5);
            AddOrderBy(x => x.Price, descending: true);   // value-type key boxed into object
            AddOrderBy(x => x.Name);
            ApplyPaging(10, 5);
        }
    }

    [Fact]
    public void ObjectTypedOrdering_TranslatesToOrderByAndPaging()
    {
        using var context = new QueryContext();

        var sql = SpecificationEvaluator.Apply(context.Set<Priced>(), new PagedSpec()).ToQueryString();

        Assert.Matches(@"ORDER BY \[\w+\]\.\[Price\] DESC, \[\w+\]\.\[Name\]", sql);
        Assert.Contains("OFFSET", sql);
        Assert.Contains("FETCH NEXT", sql);
        Assert.Contains("[Price] >", sql);
    }

    [Fact]
    public void CountQuery_HasNoOrderingOrPaging()
    {
        using var context = new QueryContext();

        var sql = SpecificationEvaluator.ApplyCriteria(context.Set<Priced>(), new PagedSpec()).ToQueryString();

        Assert.DoesNotContain("ORDER BY", sql);
        Assert.DoesNotContain("OFFSET", sql);
    }
}
