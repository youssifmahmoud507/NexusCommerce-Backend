using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SqlErrorTranslatorTests
{
    private static readonly SqlErrorTranslator Translator =
        new(new SqlErrorCatalog(Array.Empty<ISqlErrorMap>()));

    private static SqlFault Fault(int number) =>
        new(number, 16, 1, "internal SQL text dbo.secret_table", "dbo.usp_Secret", 99);

    // U-13
    [Theory]
    [InlineData(229, "Database.PermissionDenied", ErrorType.Unexpected)]
    [InlineData(230, "Database.PermissionDenied", ErrorType.Unexpected)]
    [InlineData(297, "Database.PermissionDenied", ErrorType.Unexpected)]
    [InlineData(300, "Database.PermissionDenied", ErrorType.Unexpected)]
    [InlineData(-2, "Database.Timeout", ErrorType.Unavailable)]
    [InlineData(53, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(233, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(4060, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(18456, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(10053, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(10054, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(10060, "Database.Unavailable", ErrorType.Unavailable)]
    [InlineData(1205, "Database.DeadlockVictim", ErrorType.Unavailable)]
    [InlineData(51130, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(52214, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(50090, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(51120, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(99999, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(547, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(2601, "Common.Unexpected", ErrorType.Unexpected)]
    [InlineData(2627, "Common.Unexpected", ErrorType.Unexpected)]
    public void Translate_MapsTechnicalNumbers(int number, string code, ErrorType type)
    {
        var translation = Translator.Translate(Fault(number));

        Assert.Equal(code, translation.PublicError.Code);
        Assert.Equal(type, translation.PublicError.Type);
    }

    [Theory]
    [InlineData(229)]
    [InlineData(-2)]
    [InlineData(51130)]
    [InlineData(1205)]
    public void PublicError_NeverContainsSqlDetails(int number)
    {
        var error = Translator.Translate(Fault(number)).PublicError;

        var text = error.Code + " " + error.Message + " " + error;
        Assert.DoesNotContain(number.ToString(), error.Message);
        Assert.DoesNotContain("secret", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("usp_", text);
        Assert.Null(error.Details);
    }

    [Fact]
    public void Diagnostic_CarriesTheFullFault()
    {
        var fault = Fault(51130);

        var translation = Translator.Translate(fault);

        Assert.Same(fault, translation.Diagnostic);
        Assert.Equal(51130, translation.Diagnostic.Number);
        Assert.Equal("dbo.usp_Secret", translation.Diagnostic.Procedure);
    }
}

