using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.UnitTests.Application;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class IdempotencyKeyTests
{
    private static string Key(int length) => new('a', length);

    // U-09
    [Theory]
    [InlineData(15, 100, false)]
    [InlineData(16, 100, true)]
    [InlineData(100, 100, true)]
    [InlineData(101, 100, false)]
    [InlineData(56, 56, true)]
    [InlineData(57, 56, false)]
    public void Parse_Length_Boundaries(int length, int max, bool valid)
    {
        var result = IdempotencyKey.Parse(Key(length), max);

        Assert.Equal(valid, result.IsSuccess);
        if (!valid) Assert.Equal("Idempotency.KeyInvalid", result.Error.Code);
    }

    [Theory]
    [InlineData("abcdefghijklmnop qr")]
    [InlineData("abcdefghijklmnop/qr")]
    [InlineData("abcdefghijklmnop\u00E9qr")]
    public void Parse_DisallowedCharacters_Invalid(string raw) =>
        Assert.Equal("Idempotency.KeyInvalid", IdempotencyKey.Parse(raw).Error.Code);

    [Fact]
    public void Parse_AllowedPunctuation_Valid()
    {
        var result = IdempotencyKey.Parse("Order.123:retry-1_ok");

        Assert.True(result.TryGetValue(out var key));
        Assert.Equal("Order.123:retry-1_ok", key.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Parse_MissingKey_ReportsKeyRequired(string? raw)
    {
        var result = IdempotencyKey.Parse(raw);

        Assert.True(result.IsFailure);
        Assert.Equal("Idempotency.KeyRequired", result.Error.Code);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(101)]
    public void Parse_MisconfiguredMaxLength_ReturnsUnexpected(int max) =>
        Assert.Equal("Common.Unexpected", IdempotencyKey.Parse(Key(20), max).Error.Code);

    [Fact]
    public void ToString_DoesNotPrintKey()
    {
        IdempotencyKey.Parse(Key(20)).TryGetValue(out var key);

        Assert.DoesNotContain("aaaa", key!.ToString());
    }
}
