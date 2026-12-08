using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.UnitTests.Domain;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ErrorTests
{
    [Fact]
    public void Factories_SetExpectedType()
    {
        Assert.Equal(ErrorType.Validation, Error.Validation("A.B", "m").Type);
        Assert.Equal(ErrorType.Unauthorized, Error.Unauthorized("A.B", "m").Type);
        Assert.Equal(ErrorType.Forbidden, Error.Forbidden("A.B", "m").Type);
        Assert.Equal(ErrorType.NotFound, Error.NotFound("A.B", "m").Type);
        Assert.Equal(ErrorType.Conflict, Error.Conflict("A.B", "m").Type);
        Assert.Equal(ErrorType.BusinessRule, Error.BusinessRule("A.B", "m").Type);
        Assert.Equal(ErrorType.Unavailable, Error.Unavailable("A.B", "m").Type);
        Assert.Equal(ErrorType.Unexpected, Error.Unexpected("A.B", "m").Type);
    }

    private static readonly string[] expected = ["required"];

    [Fact]
    public void Validation_KeepsDetails()
    {
        var details = new Dictionary<string, string[]> { ["name"] = ["required"] };

        var error = Error.Validation("Common.ValidationFailed", "Invalid.", details);

        Assert.Equal(expected, error.Details!["name"]);
    }

    [Fact]
    public void ToString_ContainsTypeAndCodeOnly()
    {
        var error = Error.Conflict("Idempotency.KeyConflict", "secret-looking message");

        Assert.Equal("Conflict:Idempotency.KeyConflict", error.ToString());
    }
}
