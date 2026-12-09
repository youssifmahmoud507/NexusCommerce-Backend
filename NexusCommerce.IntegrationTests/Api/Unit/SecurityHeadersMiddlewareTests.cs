using NexusCommerce.Api.Middleware;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SecurityHeadersMiddlewareTests
{
    private static async Task<Microsoft.AspNetCore.Http.DefaultHttpContext> Run(
        string path, int status, string? existingCache = null)
    {
        var (context, feature) = TestHttp.NewContext(path);
        context.Response.Headers["Server"] = "Kestrel";
        if (existingCache is not null) context.Response.Headers["Cache-Control"] = existingCache;

        var middleware = new SecurityHeadersMiddleware(ctx =>
        {
            ctx.Response.StatusCode = status;
            return Task.CompletedTask;
        });

        await middleware.InvokeAsync(context);
        await feature.FireOnStartingAsync();
        return context;
    }

    [Theory]
    [InlineData(200)]
    [InlineData(404)]
    [InlineData(500)]
    public async Task Headers_ArePresentOnEveryStatus(int status)
    {
        var context = await Run("/api/v1/things", status);
        var headers = context.Response.Headers;

        Assert.Equal("nosniff", headers["X-Content-Type-Options"].ToString());
        Assert.Equal("DENY", headers["X-Frame-Options"].ToString());
        Assert.Equal("no-referrer", headers["Referrer-Policy"].ToString());
        Assert.Equal("no-store", headers["Cache-Control"].ToString());
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", headers["Content-Security-Policy"].ToString());
        Assert.False(string.IsNullOrEmpty(headers["Permissions-Policy"].ToString()));
    }

    [Fact]
    public async Task ServerHeader_IsRemoved() =>
        Assert.False((await Run("/api/v1/things", 200)).Response.Headers.ContainsKey("Server"));

    [Fact]
    public async Task DocumentationPath_HasNoDefaultCsp_ButKeepsTheOtherHeaders()
    {
        var context = await Run("/swagger/index.html", 200);

        Assert.False(context.Response.Headers.ContainsKey("Content-Security-Policy"));
        Assert.Equal("nosniff", context.Response.Headers["X-Content-Type-Options"].ToString());
    }

    [Fact]
    public async Task ExistingCacheControl_IsKept() =>
        Assert.Equal("max-age=60",
            (await Run("/api/v1/things", 200, existingCache: "max-age=60")).Response.Headers["Cache-Control"].ToString());

    [Fact]
    public async Task OtherPathStartingWithSwagger_IsNotTreatedAsDocumentation()
    {
        var context = await Run("/swaggerish", 200);

        Assert.True(context.Response.Headers.ContainsKey("Content-Security-Policy"));
    }
}



