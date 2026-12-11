using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.Logging;
using NexusCommerce.Api.Middleware;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]

public class RequestLoggingMiddlewareTests
{
    private static HttpContext SecretContext()
    {
        var (context, _) = TestHttp.NewContext("/api/v1/things/6f1d0c52-secret-id");
        context.Request.QueryString = new QueryString("?token=secret-query-token&password=hunter2");
        context.Request.Headers["Authorization"] = "Bearer secret-bearer-value";
        context.Request.Headers["Cookie"] = "session=secret-cookie";
        context.SetEndpoint(new RouteEndpoint(
            _ => Task.CompletedTask,
            RoutePatternFactory.Parse("api/v1/things/{id}"),
            0,
            EndpointMetadataCollection.Empty,
            "test"));
        return context;
    }

    [Fact]
    public async Task LogsTheRouteTemplate_NotThePathQueryOrHeaders()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var middleware = new RequestLoggingMiddleware(ctx => { ctx.Response.StatusCode = 404; return Task.CompletedTask; }, logger);

        await middleware.InvokeAsync(SecretContext());

        var entry = Assert.Single(logger.Entries);
        var everything = entry.Message + " " + entry.State;
        Assert.Contains("api/v1/things/{id}", everything);
        Assert.Contains("404", everything);
        Assert.DoesNotContain("secret", everything);
        Assert.DoesNotContain("hunter2", everything);
        Assert.DoesNotContain("6f1d0c52", everything);
        Assert.DoesNotContain("Bearer", everything);
        Assert.Equal(LogLevel.Information, entry.Level);
    }

    [Fact]
    public async Task UnmatchedRoute_IsLoggedAsUnmatched()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var (context, _) = TestHttp.NewContext("/nothing/here/123");

        await new RequestLoggingMiddleware(_ => Task.CompletedTask, logger).InvokeAsync(context);

        var entry = Assert.Single(logger.Entries);
        Assert.Contains("unmatched", entry.Message);
        Assert.DoesNotContain("123", entry.Message);
    }

    [Fact]
    public async Task ServerError_IsLoggedAsError()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var (context, _) = TestHttp.NewContext();

        await new RequestLoggingMiddleware(ctx => { ctx.Response.StatusCode = 503; return Task.CompletedTask; }, logger)
            .InvokeAsync(context);

        Assert.Equal(LogLevel.Error, Assert.Single(logger.Entries).Level);
    }

    [Fact]
    public async Task ExceptionPassingThrough_IsNotSwallowed_AndIsLoggedAs500()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var (context, _) = TestHttp.NewContext();
        var middleware = new RequestLoggingMiddleware(_ => Task.FromException(new InvalidOperationException("boom")), logger);

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));

        var entry = Assert.Single(logger.Entries);
        Assert.Contains("500", entry.Message);
        Assert.DoesNotContain("boom", entry.Message);
    }

    [Fact]
    public async Task AuthenticatedUser_IsLoggedById()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var (context, _) = TestHttp.NewContext();
        var userId = Guid.NewGuid();
        context.User = new System.Security.Claims.ClaimsPrincipal(new System.Security.Claims.ClaimsIdentity(
            new[] { new System.Security.Claims.Claim("sub", userId.ToString()) }, "test"));

        await new RequestLoggingMiddleware(_ => Task.CompletedTask, logger).InvokeAsync(context);

        Assert.Contains(userId.ToString(), Assert.Single(logger.Entries).Message);
    }
}



