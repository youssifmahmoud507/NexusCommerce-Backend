using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NexusCommerce.IntegrationTests.Infrastructure;

namespace NexusCommerce.IntegrationTests.Api.Host;

/// <summary>Regression tests for the Module 1 security review (SEC-M01-002 and SEC-M01-005).</summary>
[Trait("Layer", "Api")]
[Trait("Module", "Foundation")]
public class SecurityRegressionTests
{
    private static HttpRequestMessage AsUser(string path, Guid user, string? address = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.Add("X-Test-User", user.ToString());
        if (address is not null) request.Headers.Add(TestRemoteIpStartupFilter.HeaderName, address);
        return request;
    }

    // SEC-M01-002: the "authenticated" policy must partition by user, not by IP.
    // The in-memory test server gives every caller the same (missing) remote address, so before the fix
    // the second user shared the first user's bucket and was throttled.
    [Fact]
    public async Task AuthenticatedRateLimit_GivesEachUserHisOwnBucket_EvenFromTheSameAddress()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };
        factory.Settings["RateLimiting:AuthenticatedPermitLimit"] = "2";
        var client = factory.CreateClient();
        var userA = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var userB = Guid.Parse("22222222-2222-2222-2222-222222222222");

        var a1 = await client.SendAsync(AsUser("/test-api/limited-user", userA));
        var a2 = await client.SendAsync(AsUser("/test-api/limited-user", userA));
        var a3 = await client.SendAsync(AsUser("/test-api/limited-user", userA));
        var b1 = await client.SendAsync(AsUser("/test-api/limited-user", userB));

        Assert.Equal(HttpStatusCode.OK, a1.StatusCode);
        Assert.Equal(HttpStatusCode.OK, a2.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, a3.StatusCode);   // user A is throttled ...
        Assert.Equal(HttpStatusCode.OK, b1.StatusCode);                // ... user B is not
    }

    // SEC-M01-002 (second half): one user is limited as one user, however many addresses he comes from.
    [Fact]
    public async Task AuthenticatedRateLimit_SharesOneBucket_ForOneUserAcrossAddresses()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };
        factory.Settings["RateLimiting:AuthenticatedPermitLimit"] = "2";
        var client = factory.CreateClient();
        var user = Guid.Parse("33333333-3333-3333-3333-333333333333");

        var first = await client.SendAsync(AsUser("/test-api/limited-user", user, "10.0.0.1"));
        var second = await client.SendAsync(AsUser("/test-api/limited-user", user, "10.0.0.2"));
        var third = await client.SendAsync(AsUser("/test-api/limited-user", user, "10.0.0.3"));

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
    }

    // SEC-M01-005: every endpoint the application maps must state whether it is anonymous or protected,
    // so that a later fail-closed fallback policy cannot silently change the health or OpenAPI endpoints.
    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public void EveryMappedEndpoint_DeclaresAuthorizationOrAnonymousAccess(string environment)
    {
        using var factory = new NexusApiFactory { EnvironmentName = environment };
        _ = factory.CreateClient(); // starts the host so that the endpoints are built

        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>().ToList();

        var undeclared = endpoints
            .Where(e => !(e.RoutePattern.RawText ?? string.Empty).StartsWith("/test-api", StringComparison.OrdinalIgnoreCase))
            .Where(e => e.Metadata.GetMetadata<IAllowAnonymous>() is null && !e.Metadata.GetOrderedMetadata<IAuthorizeData>().Any())
            .Select(e => e.RoutePattern.RawText ?? e.DisplayName ?? "(unnamed)")
            .ToList();

        Assert.Contains(endpoints, e => e.RoutePattern.RawText == "/health/live");   // the enumeration really saw the app's endpoints
        Assert.True(undeclared.Count == 0, "Endpoints without authorization metadata: " + string.Join("; ", undeclared));
    }
}
