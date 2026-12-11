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
    public void Success_IsSharedInstance_NoAllocationPerCall() =>
        Assert.Same(Result.Success(), Result.Success());

    [Fact]
    public void SuccessOfT_ReturnsValue()
    {
        var result = Result.Success(42);

        Assert.True(result.IsSuccess);
        Assert.True(result.TryGetValue(out var value));
        Assert.Equal(42, value);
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

    // U-02 (no-throw version): misuse is safe, never an exception
    [Fact]
    public void TryGetValue_OnFailure_ReturnsFalseAndDefault()
    {
        var result = Result.Failure<int>(Sample);

        Assert.False(result.TryGetValue(out var value));
        Assert.Equal(0, value);
    }

    [Fact]
    public void Error_OnSuccess_ReturnsNoneSentinel()
    {
        Assert.Same(Error.None, Result.Success().Error);
        Assert.Same(Error.None, Result.Success(1).Error);
    }

    [Fact]
    public void GetValueOrDefault_UsesFallbackOnFailure()
    {
        Assert.Equal(7, Result.Failure<int>(Sample).GetValueOrDefault(7));
        Assert.Equal(1, Result.Success(1).GetValueOrDefault(7));
    }

    // U-03 (no-throw version): anonymous failures become Common.Unexpected
    [Fact]
    public void Failure_NullError_BecomesUnexpectedFailure()
    {
        var plain = Result.Failure(null);
        var typed = Result.Failure<int>(null);

        Assert.True(plain.IsFailure);
        Assert.Equal("Common.Unexpected", plain.Error.Code);
        Assert.Equal(ErrorType.Unexpected, plain.Error.Type);
        Assert.True(typed.IsFailure);
        Assert.Equal("Common.Unexpected", typed.Error.Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Failure_EmptyCode_BecomesUnexpectedFailure(string code)
    {
        var result = Result.Failure(new Error(code, "msg", ErrorType.Conflict));

        Assert.True(result.IsFailure);
        Assert.Equal("Common.Unexpected", result.Error.Code);
        Assert.Equal(ErrorType.Unexpected, result.Error.Type);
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
