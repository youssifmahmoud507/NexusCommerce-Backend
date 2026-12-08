using System.Globalization;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.UnitTests.Domain;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class MoneyRulesTests
{
    private static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    // U-04
    [Theory]
    [InlineData("0")]
    [InlineData("0.01")]
    [InlineData("999999999.99")]
    [InlineData("1000000000.00")]
    [InlineData("12.5")]
    [InlineData("12.500")]
    public void IsValid_ValidAmounts_ReturnsTrue(string amount) =>
        Assert.True(MoneyRules.IsValid(D(amount)));

    // U-05
    [Theory]
    [InlineData("-0.01")]
    [InlineData("1000000000.01")]
    [InlineData("1.001")]
    [InlineData("0.005")]
    public void IsValid_InvalidAmounts_ReturnsFalse(string amount) =>
        Assert.False(MoneyRules.IsValid(D(amount)));

    [Fact]
    public void Constants_MatchSqlDomain()
    {
        Assert.Equal(1_000_000_000.00m, MoneyRules.MaxAmount);
        Assert.Equal(2, MoneyRules.Scale);
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("0.01", true)]
    [InlineData("1000000000.00", true)]
    [InlineData("1000000000.01", false)]
    [InlineData("-1", false)]
    public void IsValidPositive_RequiresGreaterThanZero(string amount, bool expected) =>
        Assert.Equal(expected, MoneyRules.IsValidPositive(D(amount)));
}
