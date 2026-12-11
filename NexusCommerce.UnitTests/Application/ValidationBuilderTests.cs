using NexusCommerce.Application.Abstractions.Validation;

namespace NexusCommerce.UnitTests.Application;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ValidationBuilderTests
{
    // U-11
    [Fact]
    public void AllRulesPassing_IsValid()
    {
        var result = new ValidationBuilder()
            .Required("x", "name")
            .MaxLength("abc", 3, "name")
            .Range(5, 1, 10, "count")
            .NotEmptyGuid(Guid.NewGuid(), "id")
            .Money(10.50m, "price")
            .Quantity(99, "qty")
            .UtcDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), "at")
            .Build();

        Assert.True(result.IsValid);
        Assert.True(result.ToResult().IsSuccess);
    }

    private static readonly string[] expected = ["name", "title", "count", "id", "price", "qty", "at"];
    private static readonly string[] expectedArray = ["Required", "MaxLength", "Range", "NotEmpty", "Money", "Quantity", "UtcRequired"];
    private static readonly string[] expectedArray0 = ["Required", "Custom"];

    [Fact]
    public void EachBrokenRule_ProducesOneFailureWithFieldName()
    {
        var result = new ValidationBuilder()
            .Required(" ", "name")
            .MaxLength("abcd", 3, "title")
            .Range(11, 1, 10, "count")
            .NotEmptyGuid(Guid.Empty, "id")
            .Money(1.001m, "price")
            .Quantity(100, "qty")
            .UtcDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Local), "at")
            .Build();

        Assert.Equal(7, result.Failures.Count);
        Assert.Equal(
            expected,
            result.Failures.Select(f => f.Field).ToArray());
        Assert.Equal(
            expectedArray,
            result.Failures.Select(f => f.Code).ToArray());
    }

    [Fact]
    public void MaxLength_NullValue_IsNotAFailure() =>
        Assert.True(new ValidationBuilder().MaxLength(null, 3, "name").Build().IsValid);

    [Fact]
    public void ToError_GroupsCodesByField()
    {
        var result = new ValidationBuilder()
            .Required(null, "name")
            .Add("name", "Custom", "custom")
            .Build();

        var error = result.ToError();

        Assert.Equal("Common.ValidationFailed", error.Code);
        Assert.Equal(expectedArray0, error.Details!["name"]);
        Assert.True(result.ToResult().IsFailure);
    }
}
