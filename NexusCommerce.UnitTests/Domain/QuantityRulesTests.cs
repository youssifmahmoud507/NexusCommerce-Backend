using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.UnitTests.Domain;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class QuantityRulesTests
{
    // U-06
    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    public void IsValid_InRange_ReturnsTrue(int quantity) =>
        Assert.True(QuantityRules.IsValid(quantity));

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(int.MaxValue)]
    public void IsValid_OutOfRange_ReturnsFalse(int quantity) =>
        Assert.False(QuantityRules.IsValid(quantity));
}
