using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.UnitTests.Domain;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ResultTests
{
    private static readonly Error Sample = Error.NotFound("Test.Missing", "Not found.");

    // U-01
    [Fact]
    public void Success_NoValue_IsSuccessWithoutError()
    {
        var result = Result.Success();

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);
    }

    [Fact]
    public void SuccessOfT_ReturnsValue()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void Failure_CarriesError()
    {
        var result = Result.Failure(Sample);

        Assert.True(result.IsFailure);
        Assert.Same(Sample, result.Error);
    }

    [Fact]
    public void FailureOfT_CarriesError()
    {
        var result = Result.Failure<int>(Sample);

        Assert.True(result.IsFailure);
        Assert.Equal("Test.Missing", result.Error.Code);
    }

    // U-02
    [Fact]
    public void Value_OnFailure_ThrowsInvalidOperation()
    {
        var result = Result.Failure<int>(Sample);

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void Error_OnSuccess_ThrowsInvalidOperation()
    {
        Assert.Throws<InvalidOperationException>(() => Result.Success().Error);
        Assert.Throws<InvalidOperationException>(() => Result.Success(1).Error);
    }

    // U-03
    [Fact]
    public void Failure_NullError_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => Result.Failure(null!));
        Assert.Throws<ArgumentException>(() => Result.Failure<int>(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Failure_EmptyCode_ThrowsArgumentException(string code)
    {
        var bad = new Error(code, "msg", ErrorType.Unexpected);

        Assert.Throws<ArgumentException>(() => Result.Failure(bad));
    }

    [Fact]
    public void Match_ChoosesBranchBySuccess()
    {
        Assert.Equal("ok", Result.Success().Match(() => "ok", e => "fail"));
        Assert.Equal("fail:Test.Missing", Result.Failure(Sample).Match(() => "ok", e => "fail:" + e.Code));
        Assert.Equal(43, Result.Success(42).Match(v => v + 1, e => -1));
        Assert.Equal(-1, Result.Failure<int>(Sample).Match(v => v + 1, e => -1));
    }
}
