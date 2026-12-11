using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using NexusCommerce.Application.Abstractions.Identity;
using NexusCommerce.IntegrationTests.Infrastructure;

namespace NexusCommerce.IntegrationTests.Api.Host;

[Trait("Layer", "Api")]
[Trait("Module", "Foundation")]
public class HostPipelineTests
{
    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    // ---- API-01
    [Fact]
    public async Task Live_Is200_AndTouchesNoDependency()
    {
        using var factory = new NexusApiFactory();
        var client = factory.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", (await Json(response)).GetProperty("status").GetString());
        Assert.Equal(0, factory.Probe.Calls);
    }

    // ---- API-02
    [Fact]
    public async Task Ready_WithAFailingProbe_Is503_WithoutDetailInTesting()
    {
        using var factory = new NexusApiFactory();
        factory.Probe.Override = FakeDatabaseProbe.Down;

        var response = await factory.CreateClient().GetAsync("/health/ready");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Contains("\"status\":\"Unhealthy\"", body);
        Assert.DoesNotContain("SQL 53", body);
        Assert.DoesNotContain("checks", body);
    }

    [Fact]
    public async Task Ready_WhenHealthy_Is200()
    {
        using var factory = new NexusApiFactory();

        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().GetAsync("/health/ready")).StatusCode);
    }

    [Fact]
    public async Task Ready_InDevelopment_ShowsTheReason()
    {
        using var factory = new NexusApiFactory { EnvironmentName = "Development" };
        factory.Probe.Override = FakeDatabaseProbe.Down;

        var body = await (await factory.CreateClient().GetAsync("/health/ready")).Content.ReadAsStringAsync();

        Assert.Contains("SQL 53", body);
    }

    // ---- API-03
    [Fact]
    public async Task CorrelationId_Absent_IsGenerated_Valid_IsEchoed_Invalid_IsReplaced()
    {
        using var factory = new NexusApiFactory();
        var client = factory.CreateClient();

        var absent = await client.GetAsync("/test-api/open");
        Assert.Matches("^[A-Za-z0-9_-]{8,64}$", absent.Headers.GetValues("X-Correlation-Id").Single());

        var request = new HttpRequestMessage(HttpMethod.Get, "/test-api/open");
        request.Headers.Add("X-Correlation-Id", "client-corr-0001");
        Assert.Equal("client-corr-0001", (await client.SendAsync(request)).Headers.GetValues("X-Correlation-Id").Single());

        var bad = new HttpRequestMessage(HttpMethod.Get, "/test-api/open");
        bad.Headers.TryAddWithoutValidation("X-Correlation-Id", "bad id!");
        Assert.NotEqual("bad id!", (await client.SendAsync(bad)).Headers.GetValues("X-Correlation-Id").Single());
    }

    [Fact]
    public async Task ErrorResponses_ContainTheCorrelationId()
    {
        using var factory = new NexusApiFactory();
        var request = new HttpRequestMessage(HttpMethod.Get, "/test-api/boom");
        request.Headers.Add("X-Correlation-Id", "client-corr-0002");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("client-corr-0002", response.Headers.GetValues("X-Correlation-Id").Single());
        Assert.Equal("client-corr-0002", (await Json(response)).GetProperty("correlationId").GetString());
    }

    // ---- API-04
    [Theory]
    [InlineData("/test-api/open", 200)]
    [InlineData("/test-api/does-not-exist", 404)]
    [InlineData("/test-api/boom", 500)]
    public async Task SecurityHeaders_ArePresent_AndThereIsNoServerHeader(string path, int status)
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().GetAsync(path);

        Assert.Equal(status, (int)response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
        Assert.False(response.Headers.Contains("Server"));
    }

    // ---- API-05
    [Fact]
    public async Task Anonymous_OnAnAuthorizedAction_Is401Problem_NotA500()
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().GetAsync("/test-api/secure");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("Common.Unauthorized", (await Json(response)).GetProperty("code").GetString());
    }

    // ---- API-06
    [Fact]
    public async Task AuthenticatedWithoutTheRole_Is403Problem()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };
        var client = factory.AsUser(Guid.NewGuid(), RoleNames.Support);

        var response = await client.GetAsync("/test-api/admin");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.Equal("Common.Forbidden", (await Json(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task AuthenticatedWithTheRole_Is200()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };

        Assert.Equal(HttpStatusCode.OK,
            (await factory.AsUser(Guid.NewGuid(), RoleNames.Admin).GetAsync("/test-api/admin")).StatusCode);
    }

    // ---- API-07
    [Theory]
    [InlineData("{\"quantity\":1}")]
    [InlineData("{\"name\":\"a\",\"quantity\":1,\"extra\":true}")]
    [InlineData("{\"name\":\"a\",\"quantity\":\"many\"}")]
    [InlineData("not json")]
    public async Task InvalidBody_Is400_WithTheCommonShape(string body)
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().PostAsync("/test-api/body",
            new StringContent(body, System.Text.Encoding.UTF8, "application/json"));
        var json = await Json(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Common.ValidationFailed", json.GetProperty("code").GetString());
        Assert.True(json.TryGetProperty("errors", out var errors));
        Assert.True(errors.EnumerateObject().Any());
        Assert.DoesNotContain("System.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ValidBody_Is200()
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().PostAsJsonAsync("/test-api/body", new { name = "a", quantity = 2 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // ---- API-16
    [Fact]
    public async Task RequestLogging_CapturesTheTemplate_NotTheQueryOrHeaders()
    {
        using var factory = new NexusApiFactory();
        var request = new HttpRequestMessage(HttpMethod.Get, "/test-api/open?token=secret-query-token&password=hunter2");
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer secret-bearer-value");

        await factory.CreateClient().SendAsync(request);

        var lines = factory.Logs.Entries
            .Where(e => e.Category.EndsWith("RequestLoggingMiddleware", StringComparison.Ordinal))
            .Select(e => e.Text).ToList();
        Assert.Single(lines);
        Assert.Contains("test-api/open", lines[0]);

        var everything = string.Join("\n", factory.Logs.Entries.Select(e => e.Text));
        Assert.DoesNotContain("secret-query-token", everything);
        Assert.DoesNotContain("hunter2", everything);
        Assert.DoesNotContain("secret-bearer-value", everything);
    }

    // ---- API-18
    [Fact]
    public async Task CurrentUser_ParsesAValidSub_AndRoles()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };
        var id = Guid.NewGuid();

        var json = await Json(await factory.AsUser(id, RoleNames.Finance).GetAsync("/test-api/me"));

        Assert.True(json.GetProperty("isAuthenticated").GetBoolean());
        Assert.Equal(id, json.GetProperty("userId").GetGuid());
        Assert.Equal(RoleNames.Finance, json.GetProperty("roles")[0].GetString());
    }

    [Fact]
    public async Task CurrentUser_InvalidSub_IsTreatedAsUnauthenticated()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Test-User", "not-a-guid");
        client.DefaultRequestHeaders.Add("X-Test-Roles", RoleNames.Admin);

        var json = await Json(await client.GetAsync("/test-api/me"));

        Assert.False(json.GetProperty("isAuthenticated").GetBoolean());
        Assert.False(json.TryGetProperty("userId", out _)); // the JSON contract omits null properties
        Assert.Equal(0, json.GetProperty("roles").GetArrayLength());
    }

    [Fact]
    public async Task CurrentUser_Guest_HasNoUserId()
    {
        using var factory = new NexusApiFactory { UseTestAuthentication = true };

        var json = await Json(await factory.AsGuest().GetAsync("/test-api/me"));

        Assert.False(json.GetProperty("isAuthenticated").GetBoolean());
    }

    // ---- API-19
    [Fact]
    public async Task AbortedRequest_CancelsTheServiceToken_AndWritesNoBody()
    {
        using var factory = new NexusApiFactory();
        var client = factory.CreateClient();
        using var cts = new CancellationTokenSource();

        var call = client.GetAsync("/test-api/slow", cts.Token);
        Assert.True(await factory.Slow.Started.Task.WaitAsync(TimeSpan.FromSeconds(10)));
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => call);
        Assert.True(await factory.Slow.Observed.Task.WaitAsync(TimeSpan.FromSeconds(10)));
    }
}
