using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NexusCommerce.Api.Health;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.IntegrationTests.Infrastructure;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class HealthChecksTests
{
    private static readonly HealthCheckContext Context = new();

    [Fact]
    public async Task LiveCheck_IsHealthy() =>
        Assert.Equal(HealthStatus.Healthy, (await new LiveCheck().CheckHealthAsync(Context)).Status);

    [Fact]
    public async Task Readiness_Healthy_WhenBothConnectionsWork()
    {
        var result = await new DatabaseReadinessCheck(new FakeDatabaseProbe()).CheckHealthAsync(Context);

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Theory]
    [InlineData(DbPrincipal.App)]
    [InlineData(DbPrincipal.Ops)]
    public async Task Readiness_Unhealthy_WhenOneConnectionIsDown(DbPrincipal down)
    {
        var probe = new FakeDatabaseProbe
        {
            Override = p => p == down ? FakeDatabaseProbe.Down(p) : FakeDatabaseProbe.Healthy(p)
        };

        var result = await new DatabaseReadinessCheck(probe).CheckHealthAsync(Context);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains(down.ToString(), result.Description);
    }

    [Fact]
    public async Task Signature_Healthy_ForTheExpectedRoles() =>
        Assert.Equal(HealthStatus.Healthy,
            (await new PrincipalSignatureCheck(new FakeDatabaseProbe()).CheckHealthAsync(Context)).Status);

    [Fact]
    public async Task Signature_Unhealthy_WhenAConnectionRunsAsAnOverPrivilegedLogin()
    {
        var probe = new FakeDatabaseProbe
        {
            Override = p => new DatabaseProbeResult(p, true, new PrincipalSignature("dbo", true, true, true, true, true), null)
        };

        var result = await new PrincipalSignatureCheck(probe).CheckHealthAsync(Context);

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
        Assert.Contains("sysadmin", result.Description);
    }

    [Fact]
    public async Task Signature_Unhealthy_WhenThereIsNoSignature()
    {
        var probe = new FakeDatabaseProbe { Override = FakeDatabaseProbe.Down };

        Assert.Equal(HealthStatus.Unhealthy, (await new PrincipalSignatureCheck(probe).CheckHealthAsync(Context)).Status);
    }

    private static async Task<(int Status, string Body)> Write(bool details)
    {
        var context = new DefaultHttpContext { RequestServices = new ServiceCollection().BuildServiceProvider() };
        context.Response.Body = new MemoryStream();
        var report = new HealthReport(new Dictionary<string, HealthReportEntry>
        {
            ["database"] = new(HealthStatus.Unhealthy, "App: The database is not reachable (SQL 53).", TimeSpan.Zero, null, null)
        }, TimeSpan.Zero);

        await HealthResponseWriter.WriteAsync(context, report, details);

        context.Response.Body.Seek(0, SeekOrigin.Begin);
        return (context.Response.StatusCode, new StreamReader(context.Response.Body).ReadToEnd());
    }

    [Fact]
    public async Task Writer_WithoutDetails_ShowsOnlyTheStatus()
    {
        var (_, body) = await Write(details: false);

        Assert.Contains("\"status\":\"Unhealthy\"", body);
        Assert.DoesNotContain("SQL 53", body);
        Assert.DoesNotContain("database", body);
    }

    [Fact]
    public async Task Writer_WithDetails_ShowsTheChecks()
    {
        var (_, body) = await Write(details: true);

        Assert.Contains("SQL 53", body);
        Assert.Contains("\"name\":\"database\"", body);
    }
}

