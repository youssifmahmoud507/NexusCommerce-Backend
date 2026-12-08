using NexusCommerce.Infrastructure.Persistence.Conventions;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class TriggerCatalogTests
{
    [Fact]
    public void Catalog_HasTheFortyTriggersOfTheSqlPackage() =>
        Assert.True(TriggerCatalog.Entries.Count == 40,
            $"Expected 40 triggers but found {TriggerCatalog.Entries.Count}. Run tools/Generate-TriggerCatalog.ps1 and paste the output.");

    [Fact]
    public void Entries_AreUnique()
    {
        var pairs = TriggerCatalog.Entries.Select(e => (e.Table.ToLowerInvariant(), e.Trigger.ToLowerInvariant()));

        Assert.Equal(TriggerCatalog.Entries.Count, pairs.Distinct().Count());
    }

    [Fact]
    public void For_And_ContainsTable_AreCaseInsensitive()
    {
        var first = TriggerCatalog.Entries.FirstOrDefault();
        Assert.NotNull(first);

        Assert.True(TriggerCatalog.ContainsTable(first!.Table.ToUpperInvariant()));
        Assert.Contains(first.Trigger, TriggerCatalog.For(first.Table.ToLowerInvariant()));
    }

    [Fact]
    public void UnknownTable_HasNoTriggers()
    {
        Assert.False(TriggerCatalog.ContainsTable("NoSuchTableXyz"));
        Assert.Empty(TriggerCatalog.For("NoSuchTableXyz"));
    }
}



