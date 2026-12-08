using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.UnitTests.Domain;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class UtcTimeTests
{
    // U-07: ...12.3456789Z -> ...12.345Z (floor, not round)
    [Fact]
    public void Normalize_FloorsToMilliseconds()
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, DateTimeKind.Utc).AddTicks(3_456_789);

        var result = UtcTime.Normalize(input);

        Assert.Equal(new DateTime(2026, 12, 7, 10, 30, 12, 345, DateTimeKind.Utc), result);
        Assert.Equal(DateTimeKind.Utc, result.Kind);
    }

    [Fact]
    public void Normalize_DoesNotRoundUp()
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, DateTimeKind.Utc).AddTicks(9_999_999);

        var result = UtcTime.Normalize(input);

        Assert.Equal(new DateTime(2026, 12, 7, 10, 30, 12, 999, DateTimeKind.Utc), result);
    }

    [Fact]
    public void Normalize_AlreadyMillisecondPrecise_IsUnchanged()
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, 345, DateTimeKind.Utc);

        Assert.Equal(input, UtcTime.Normalize(input));
    }

    // U-08
    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Normalize_NonUtcKind_Throws(DateTimeKind kind)
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, kind);

        Assert.Throws<ArgumentException>(() => UtcTime.Normalize(input));
    }

    [Fact]
    public void IsUtc_ReflectsKind()
    {
        Assert.True(UtcTime.IsUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.False(UtcTime.IsUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
        Assert.False(UtcTime.IsUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)));
    }
}
