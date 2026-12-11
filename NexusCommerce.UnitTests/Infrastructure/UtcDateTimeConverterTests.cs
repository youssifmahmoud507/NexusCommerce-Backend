using NexusCommerce.Infrastructure.Persistence.Conventions;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class UtcDateTimeConverterTests
{
    private static readonly UtcDateTimeConverter Converter = new();

    [Fact]
    public void ToProvider_Utc_FloorsToMilliseconds()
    {
        var input = new DateTime(2026, 12, 8, 7, 0, 0, DateTimeKind.Utc).AddTicks(9_999_999);

        var result = Converter.ConvertToProviderTyped(input);

        Assert.Equal(new DateTime(2026, 12, 8, 7, 0, 0, 999, DateTimeKind.Utc), result);
        Assert.Equal(DateTimeKind.Utc, result.Kind);
    }

    [Fact]
    public void ToProvider_Local_IsConvertedToUtc_WithoutThrowing()
    {
        var local = new DateTime(2026, 12, 8, 7, 0, 0, 123, DateTimeKind.Local);

        var result = Converter.ConvertToProviderTyped(local);

        Assert.Equal(DateTimeKind.Utc, result.Kind);
        Assert.Equal(local.ToUniversalTime(), result);
    }

    [Fact]
    public void ToProvider_Unspecified_IsTreatedAsUtc()
    {
        var input = new DateTime(2026, 12, 8, 7, 0, 0, 500, DateTimeKind.Unspecified);

        var result = Converter.ConvertToProviderTyped(input);

        Assert.Equal(DateTimeKind.Utc, result.Kind);
        Assert.Equal(input.Ticks, result.Ticks);
    }

    [Fact]
    public void FromProvider_Unspecified_BecomesUtcKind()
    {
        var stored = new DateTime(2026, 12, 8, 7, 0, 0, 345, DateTimeKind.Unspecified);

        var result = Converter.ConvertFromProviderTyped(stored);

        Assert.Equal(DateTimeKind.Utc, result.Kind);
        Assert.Equal(stored.Ticks, result.Ticks);
    }
}



