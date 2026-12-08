using NexusCommerce.Application.Abstractions.Paging;

namespace NexusCommerce.UnitTests.Application;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class PagedRequestTests
{
    private static readonly string[] Allowed = ["price", "name"];

    // U-10
    [Fact]
    public void Validate_Defaults_Are1And20()
    {
        var result = new PagedRequest().Validate(Allowed);

        Assert.True(result.TryGetValue(out var request));
        Assert.Equal(1, request.Page);
        Assert.Equal(20, request.PageSize);
        Assert.Empty(request.SortSpecs);
        Assert.Equal(0, request.Skip);
    }

    [Theory]
    [InlineData(0, 20, "page")]
    [InlineData(-1, 20, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, 101, "pageSize")]
    public void Validate_OutOfRange_FailsWithField(int page, int size, string field)
    {
        var result = new PagedRequest { Page = page, PageSize = size }.Validate(Allowed);

        Assert.True(result.IsFailure);
        Assert.Equal("Common.ValidationFailed", result.Error.Code);
        Assert.True(result.Error.Details!.ContainsKey(field));
    }

    [Fact]
    public void Validate_HugePage_FailsInsteadOfOverflowing()
    {
        var result = new PagedRequest { Page = int.MaxValue, PageSize = 100 }.Validate(Allowed);

        Assert.True(result.IsFailure);
        Assert.Contains("Page.TooLarge", result.Error.Details!["page"]);
    }

    [Fact]
    public void Validate_BoundaryValues_Pass()
    {
        Assert.True(new PagedRequest { Page = 1, PageSize = 1 }.Validate(Allowed).IsSuccess);
        Assert.True(new PagedRequest { Page = 1, PageSize = 100 }.Validate(Allowed).IsSuccess);
    }

    [Theory]
    [InlineData("price:up")]
    [InlineData("color:asc")]
    [InlineData("price:asc,price:desc")]
    [InlineData("price:asc:x")]
    [InlineData(":asc")]
    [InlineData("price,,name")]
    [InlineData("price,name,price,name,price,name")]
    public void Validate_BadSort_Fails(string sort)
    {
        var result = new PagedRequest { Sort = sort }.Validate(Allowed);

        Assert.True(result.IsFailure);
        Assert.True(result.Error.Details!.ContainsKey("sort"));
    }

    [Fact]
    public void Validate_ValidSort_UsesCanonicalFieldNames()
    {
        var result = new PagedRequest { Sort = "PRICE:DESC,name" }.Validate(Allowed);

        Assert.True(result.TryGetValue(out var request));
        Assert.Equal(new SortSpec("price", true), request.SortSpecs[0]);
        Assert.Equal(new SortSpec("name", false), request.SortSpecs[1]);
    }

    [Fact]
    public void Validate_Skip_IsComputedFromPage()
    {
        Assert.True(new PagedRequest { Page = 3, PageSize = 20 }.Validate(Allowed).TryGetValue(out var r));
        Assert.Equal(40, r.Skip);
    }

    [Fact]
    public void PagedResult_ComputesPages()
    {
        var result = new PagedResult<int>([1, 2], Page: 1, PageSize: 2, TotalCount: 5);

        Assert.Equal(3, result.TotalPages);
        Assert.True(result.HasNextPage);
        Assert.Equal(0, new PagedResult<int>([], 1, 0, 5).TotalPages);
    }
}
