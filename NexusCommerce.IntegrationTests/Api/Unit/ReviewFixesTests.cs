using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using NexusCommerce.Api.Health;
using NexusCommerce.Api.Middleware;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.IntegrationTests.Infrastructure;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ReviewFixesTests
{
    // ---- F-12
    private static System.Security.Claims.ClaimsPrincipal UserWith(Guid id) =>
        new(new System.Security.Claims.ClaimsIdentity(
            new[] { new System.Security.Claims.Claim("sub", id.ToString()) }, "test"));

    [Fact]
    public async Task AuthenticatedRequest_OpensTheUserIdScope()
    {
        var id = Guid.NewGuid();
        var (context, _) = TestHttp.NewContext();
        context.User = UserWith(id);
        var logger = new CapturingLogger<UserScopeMiddleware>();

        await new UserScopeMiddleware(_ => Task.CompletedTask, logger).InvokeAsync(context);

        Assert.Contains(logger.Scopes, s => s.TryGetValue("UserId", out var value) && (Guid)value == id);
    }

    [Fact]
    public async Task AnonymousRequest_OpensNoUserScope_AndStillRunsTheNextMiddleware()
    {
        var (context, _) = TestHttp.NewContext();
        var logger = new CapturingLogger<UserScopeMiddleware>();
        var called = false;

        await new UserScopeMiddleware(_ => { called = true; return Task.CompletedTask; }, logger).InvokeAsync(context);

        Assert.True(called);
        Assert.Empty(logger.Scopes);
    }

    // ---- F-04
    [Fact]
    public async Task RequestLogging_UsesTheRequestCompletedEvent()
    {
        var logger = new CapturingLogger<RequestLoggingMiddleware>();
        var (context, _) = TestHttp.NewContext();

        await new RequestLoggingMiddleware(_ => Task.CompletedTask, logger).InvokeAsync(context);

        Assert.Equal("Request.Completed", Assert.Single(logger.Events).Name);
    }

    [Fact]
    public async Task SignatureFailure_IsLoggedAtError_WithTheNamedEvent()
    {
        var probe = new FakeDatabaseProbe
        {
            Override = p => new DatabaseProbeResult(p, true, new PrincipalSignature("dbo", true, true, true, true, true), null)
        };
        var logger = new CapturingLogger<PrincipalSignatureCheck>();

        var result = await new PrincipalSignatureCheck(probe, logger).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Equal("Health.PrincipalSignatureFailed", Assert.Single(logger.Events).Name);
        Assert.Equal(LogLevel.Error, Assert.Single(logger.Entries).Level);
    }

    [Fact]
    public async Task SignatureSuccess_LogsNothing()
    {
        var logger = new CapturingLogger<PrincipalSignatureCheck>();

        await new PrincipalSignatureCheck(new FakeDatabaseProbe(), logger).CheckHealthAsync(new HealthCheckContext());

        Assert.Empty(logger.Events);
    }
}
