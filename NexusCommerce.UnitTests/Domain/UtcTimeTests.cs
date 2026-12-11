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

        Assert.True(result.TryGetValue(out var value));
        Assert.Equal(new DateTime(2026, 12, 7, 10, 30, 12, 345, DateTimeKind.Utc), value);
        Assert.Equal(DateTimeKind.Utc, value.Kind);
    }

    [Fact]
    public void Normalize_DoesNotRoundUp()
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, DateTimeKind.Utc).AddTicks(9_999_999);

        Assert.True(UtcTime.Normalize(input).TryGetValue(out var value));
        Assert.Equal(new DateTime(2026, 12, 7, 10, 30, 12, 999, DateTimeKind.Utc), value);
    }

    [Fact]
    public void Normalize_AlreadyMillisecondPrecise_IsUnchanged()
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, 345, DateTimeKind.Utc);

        Assert.True(UtcTime.Normalize(input).TryGetValue(out var value));
        Assert.Equal(input, value);
    }

    // U-08 (no-throw version): failure result
    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Normalize_NonUtcKind_ReturnsValidationFailure(DateTimeKind kind)
    {
        var input = new DateTime(2026, 12, 7, 10, 30, 12, kind);

        var result = UtcTime.Normalize(input);

        Assert.True(result.IsFailure);
        Assert.Equal("Common.ValidationFailed", result.Error.Code);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
    }

    [Fact]
    public void IsUtc_ReflectsKind()
    {
        Assert.True(UtcTime.IsUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        Assert.False(UtcTime.IsUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local)));
        Assert.False(UtcTime.IsUtc(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)));
    }
}
