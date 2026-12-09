using Microsoft.AspNetCore.Http;
using NexusCommerce.Api.Errors;
using NexusCommerce.Api.Middleware;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class CorrelationIdTests
{
    // U-19
    [Theory]
    [InlineData("abcd1234", true)]
    [InlineData("A_b-C_d-1", true)]
    [InlineData("abcdefg", false)]
    [InlineData("a1b2c3d4", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("abcdefgh ijkl", false)]
    [InlineData("abcdefgh/ijkl", false)]
    [InlineData("abcdefgh\nINJECTED", false)]
    [InlineData("abcdefgh\u00E9", false)]
    public void Validator_AcceptsOnlySafeIds(string? value, bool expected) =>
        Assert.Equal(expected, CorrelationIdValidator.IsValid(value));

    [Fact]
    public void Validator_LengthBoundaries()
    {
        Assert.True(CorrelationIdValidator.IsValid(new string('a', 8)));
        Assert.True(CorrelationIdValidator.IsValid(new string('a', 64)));
        Assert.False(CorrelationIdValidator.IsValid(new string('a', 65)));
        Assert.False(CorrelationIdValidator.IsValid(new string('a', 7)));
    }

    private static readonly Guid Generated = new("0194a1b2-c3d4-7e5f-8a6b-1c2d3e4f5a6b");

    private static async Task<(DefaultHttpContext Context, CapturingLogger<CorrelationIdMiddleware> Logger)> Run(string? header)
    {
        var (context, feature) = TestHttp.NewContext();
        if (header is not null) context.Request.Headers[ApiContextKeys.CorrelationIdHeader] = header;

        var logger = new CapturingLogger<CorrelationIdMiddleware>();
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, new FixedIdGenerator(Generated), logger);

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();
        return (context, logger);
    }

    // API-03 (unit level)
    [Fact]
    public async Task Absent_GeneratesAValidIdAndEchoesItInTheHeader()
    {
        var (context, _) = await Run(null);

        var header = context.Response.Headers[ApiContextKeys.CorrelationIdHeader].ToString();
        Assert.Equal(Generated.ToString("N"), header);
        Assert.True(CorrelationIdValidator.IsValid(header));
        Assert.Equal(header, context.Items[ApiContextKeys.CorrelationIdItem]);
    }

    [Fact]
    public async Task Valid_IsEchoed()
    {
        var (context, _) = await Run("client-corr-0001");

        Assert.Equal("client-corr-0001", context.Response.Headers[ApiContextKeys.CorrelationIdHeader].ToString());
        Assert.Equal("client-corr-0001", context.Items[ApiContextKeys.CorrelationIdItem]);
    }

    [Theory]
    [InlineData("short")]
    [InlineData("has spaces in it!")]
    [InlineData("line1\r\nX-Injected: yes")]
    public async Task Invalid_IsReplacedWithAGeneratedId(string bad)
    {
        var (context, _) = await Run(bad);

        Assert.Equal(Generated.ToString("N"), context.Response.Headers[ApiContextKeys.CorrelationIdHeader].ToString());
    }

    [Fact]
    public async Task Id_IsPlacedInTheLoggingScope()
    {
        var (_, logger) = await Run("client-corr-0001");

        Assert.Contains(logger.Scopes, s => s.TryGetValue("CorrelationId", out var v) && (string)v == "client-corr-0001");
    }

    [Fact]
    public async Task ErrorBody_ContainsTheCorrelationId()
    {
        var (context, _) = await Run("client-corr-0001");

        var problem = NexusProblemDetailsFactory.Create(context,
            NexusCommerce.Domain.SharedKernel.Error.Unexpected("Common.Unexpected", "x"), 500);

        Assert.Equal("client-corr-0001", problem.Extensions["correlationId"]);
    }
}
