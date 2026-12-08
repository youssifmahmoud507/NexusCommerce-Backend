using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SqlErrorCatalogTests
{
    private const string TestEvidence = "TEST ONLY: sql file + object; docs/Error_Code_Registry.md entry";

    private static SqlErrorMapping Mapping(int number = 52214, string code = "Test.InvalidKind", string evidence = TestEvidence) =>
        new(number, code, ErrorType.BusinessRule, "The kind is not valid.", evidence);

    private static SqlFault Fault(int number) => new(number, 16, 1, "sql text", "dbo.usp_Test", 1);

    // U-14
    [Fact]
    public void MappingWithEvidence_IsApplied()
    {
        var catalog = new SqlErrorCatalog(new[] { new TestMap(Mapping()) });
        var translator = new SqlErrorTranslator(catalog);

        var error = translator.Translate(Fault(52214)).PublicError;

        Assert.True(catalog.IsValid);
        Assert.Equal("Test.InvalidKind", error.Code);
        Assert.Equal(ErrorType.BusinessRule, error.Type);
        Assert.Equal("The kind is not valid.", error.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void MappingWithoutEvidence_IsRejectedAndReported(string evidence)
    {
        var catalog = new SqlErrorCatalog(new[] { new TestMap(Mapping(evidence: evidence)) });
        var translator = new SqlErrorTranslator(catalog);

        Assert.False(catalog.IsValid);
        Assert.Single(catalog.Problems);
        Assert.Contains("evidence", catalog.Problems[0]);
        Assert.Equal("Common.Unexpected", translator.Translate(Fault(52214)).PublicError.Code);
    }

    [Fact]
    public void DuplicateNumberWithDifferentCodes_IsRemovedAndReported()
    {
        var catalog = new SqlErrorCatalog(new[]
        {
            new TestMap(Mapping(code: "Test.One")),
            new TestMap(Mapping(code: "Test.Two"))
        });
        var translator = new SqlErrorTranslator(catalog);

        Assert.False(catalog.IsValid);
        Assert.Contains(catalog.Problems, p => p.Contains("two different codes"));
        Assert.Equal("Common.Unexpected", translator.Translate(Fault(52214)).PublicError.Code);
    }

    [Fact]
    public void ThreeRegistrationsWithAConflict_StayRemoved()
    {
        var catalog = new SqlErrorCatalog(new[]
        {
            new TestMap(Mapping(code: "Test.One")),
            new TestMap(Mapping(code: "Test.Two")),
            new TestMap(Mapping(code: "Test.One"))
        });

        Assert.False(catalog.TryGetMapping(52214, out _));
    }

    [Fact]
    public void DuplicateNumberWithSameCode_IsAccepted()
    {
        var catalog = new SqlErrorCatalog(new[] { new TestMap(Mapping()), new TestMap(Mapping()) });

        Assert.True(catalog.IsValid);
        Assert.True(catalog.TryGetMapping(52214, out var mapping));
        Assert.Equal("Test.InvalidKind", mapping.Code);
    }

    [Fact]
    public void UnregisteredNeighbor_StillUnexpected()
    {
        var translator = new SqlErrorTranslator(new SqlErrorCatalog(new[] { new TestMap(Mapping()) }));

        Assert.Equal("Common.Unexpected", translator.Translate(Fault(52215)).PublicError.Code);
    }

    [Fact]
    public void BlankCodeOrMessage_IsRejected()
    {
        var catalog = new SqlErrorCatalog(new[]
        {
            new TestMap(new SqlErrorMapping(52300, " ", ErrorType.Conflict, "m", TestEvidence)),
            new TestMap(new SqlErrorMapping(52301, "Test.X", ErrorType.Conflict, "", TestEvidence))
        });

        Assert.Equal(2, catalog.Problems.Count);
    }

    [Fact]
    public void ExplicitMapping_OverridesTechnicalClassification()
    {
        var map = new TestMap(new SqlErrorMapping(229, "Test.Denied", ErrorType.Forbidden, "No.", TestEvidence));
        var translator = new SqlErrorTranslator(new SqlErrorCatalog(new[] { map }));

        Assert.Equal("Test.Denied", translator.Translate(Fault(229)).PublicError.Code);
    }

    [Fact]
    public void NoMaps_IsValidAndEmpty()
    {
        var catalog = new SqlErrorCatalog(Array.Empty<ISqlErrorMap>());

        Assert.True(catalog.IsValid);
        Assert.False(catalog.TryGetMapping(1, out _));
    }
}

