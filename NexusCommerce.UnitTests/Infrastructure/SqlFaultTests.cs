using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SqlFaultTests
{
    [Fact]
    public void ToString_OmitsTheMessageText()
    {
        var fault = new SqlFault(51130, 16, 1, "secret message text", "dbo.usp_CleanupIdempotencyBatch", 42);

        var text = fault.ToString();

        Assert.Contains("51130", text);
        Assert.Contains("usp_CleanupIdempotencyBatch", text);
        Assert.DoesNotContain("secret message text", text);
    }

    [Fact]
    public void Faults_WithSameValues_AreEqual() =>
        Assert.Equal(new SqlFault(229, 14, 5, "m", null, 1), new SqlFault(229, 14, 5, "m", null, 1));

    [Fact]
    public void SqlTypeNames_AreSevenDistinctDboNames()
    {
        var names = new[]
        {
            SqlTypeNames.StockItemList, SqlTypeNames.AllocationInput, SqlTypeNames.PlaceOrderSellerList,
            SqlTypeNames.PlaceOrderLineList, SqlTypeNames.ReturnToSellerIdList,
            SqlTypeNames.ReturnLineInputList, SqlTypeNames.GuidList
        };

        Assert.Equal(7, names.Distinct().Count());
        Assert.All(names, n => Assert.StartsWith("dbo.", n));
    }
}

