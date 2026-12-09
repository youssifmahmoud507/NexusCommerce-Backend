using System.Net;
using System.Text;
using System.Text.Json;
using NexusCommerce.IntegrationTests.Infrastructure;

namespace NexusCommerce.IntegrationTests.Api.Host;

[Trait("Layer", "Api")]
[Trait("Module", "Foundation")]
public class HostContractTests
{
    private static async Task<JsonElement> Json(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync()).RootElement;

    private static HttpRequestMessage Post(string path, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path);
        if (key is not null) request.Headers.TryAddWithoutValidation("Idempotency-Key", key);
        return request;
    }

    // ---- API-10
    [Fact]
    public async Task IdempotencyKey_Missing_Is400KeyRequired()
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().SendAsync(Post("/test-api/idempotent", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Idempotency.KeyRequired", (await Json(response)).GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("short")]
    [InlineData("has spaces in this key!!")]
    public async Task IdempotencyKey_Invalid_Is400KeyInvalid(string key)
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().SendAsync(Post("/test-api/idempotent", key));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Idempotency.KeyInvalid", (await Json(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task IdempotencyKey_Valid_Is200_AndTheMaxLengthComesFromTheAttribute()
    {
        using var factory = new NexusApiFactory();
        var client = factory.CreateClient();

        var ok = await client.SendAsync(Post("/test-api/idempotent", new string('a', 56)));
        var tooLong = await client.SendAsync(Post("/test-api/idempotent", new string('a', 57)));

        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    // ---- API-11
    [Fact]
    public async Task Paging_Defaults()
    {
        using var factory = new NexusApiFactory();

        var json = await Json(await factory.CreateClient().GetAsync("/test-api/paged"));

        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(20, json.GetProperty("pageSize").GetInt32());
    }

    [Theory]
    [InlineData("?pageSize=101")]
    [InlineData("?page=0")]
    [InlineData("?sort=color:asc")]
    public async Task Paging_BadValues_Are400(string query)
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().GetAsync("/test-api/paged" + query);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("Common.ValidationFailed", (await Json(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task Paging_ValidSort_IsAccepted()
    {
        using var factory = new NexusApiFactory();

        var json = await Json(await factory.CreateClient().GetAsync("/test-api/paged?page=2&pageSize=5&sort=price:desc"));

        Assert.Equal(2, json.GetProperty("page").GetInt32());
        Assert.Equal("price:desc", json.GetProperty("sort")[0].GetString());
    }

    // ---- API-12
    private static HttpRequestMessage WithOrigin(HttpMethod method, string path, string origin)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Origin", origin);
        return request;
    }

    [Fact]
    public async Task Cors_AllowedOrigin_GetsTheHeaders_OtherOriginDoesNot()
    {
        using var factory = new NexusApiFactory();
        factory.Settings["Cors:AllowedOrigins:0"] = "https://app.example.com";
        var client = factory.CreateClient();

        var allowed = await client.SendAsync(WithOrigin(HttpMethod.Get, "/test-api/open", "https://app.example.com"));
        var other = await client.SendAsync(WithOrigin(HttpMethod.Get, "/test-api/open", "https://evil.example.com"));

        Assert.Equal("https://app.example.com", allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("X-Correlation-Id", allowed.Headers.GetValues("Access-Control-Expose-Headers").Single());
        Assert.False(other.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.False(allowed.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Cors_Preflight_ForAnAllowedOrigin_ListsTheAllowedMethodsAndHeaders()
    {
        using var factory = new NexusApiFactory();
        factory.Settings["Cors:AllowedOrigins:0"] = "https://app.example.com";
        var request = WithOrigin(HttpMethod.Options, "/test-api/body", "https://app.example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type,idempotency-key");

        var response = await factory.CreateClient().SendAsync(request);

        Assert.True(response.IsSuccessStatusCode);
        Assert.Equal("https://app.example.com", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("POST", response.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Cors_EmptyConfiguration_AllowsNoOrigin()
    {
        using var factory = new NexusApiFactory();

        var response = await factory.CreateClient().SendAsync(
            WithOrigin(HttpMethod.Get, "/test-api/open", "https://app.example.com"));

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // ---- API-13
    [Fact]
    public async Task RateLimiter_ThirdRequest_Is429Problem_WithRetryAfter()
    {
        using var factory = new NexusApiFactory();
        factory.Settings["RateLimiting:AnonymousPermitLimit"] = "2";
        var client = factory.CreateClient();

        var first = await client.GetAsync("/test-api/limited");
        var second = await client.GetAsync("/test-api/limited");
        var third = await client.GetAsync("/test-api/limited");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.True(third.Headers.Contains("Retry-After"));
        Assert.Equal("application/problem+json", third.Content.Headers.ContentType!.MediaType);
        Assert.Equal("Common.RateLimited", (await Json(third)).GetProperty("code").GetString());
    }

    // ---- API-14 (document and UI)
    [Theory]
    [InlineData("Development", 200)]
    [InlineData("Testing", 200)]
    [InlineData("Production", 404)]
    public async Task OpenApiDocument_IsServedOutsideProductionOnly(string environment, int expected)
    {
        using var factory = new NexusApiFactory { EnvironmentName = environment };

        var response = await factory.CreateClient().GetAsync("/openapi/v1.json");

        Assert.Equal(expected, (int)response.StatusCode);
        if (expected == 200)
        {
            Assert.True((await Json(response)).TryGetProperty("openapi", out _));
        }
    }

    [Theory]
    [InlineData("Development", 200)]
    [InlineData("Production", 404)]
    public async Task SwaggerUi_IsServedOutsideProductionOnly(string environment, int expected)
    {
        using var factory = new NexusApiFactory { EnvironmentName = environment };

        var response = await factory.CreateClient().GetAsync("/swagger/index.html");

        Assert.Equal(expected, (int)response.StatusCode);
    }

    // ---- API-15
    [Fact]
    public async Task Json_Contract_EnumAsString_DecimalAsNumber_UtcZ_NullOmitted()
    {
        using var factory = new NexusApiFactory();

        var text = await (await factory.CreateClient().GetAsync("/test-api/json")).Content.ReadAsStringAsync();

        Assert.Contains("\"kind\":\"PartialRefund\"", text);
        Assert.Contains("\"amount\":12.5", text);
        Assert.Contains("2026-12-08T07:00:00.345Z", text);
        Assert.DoesNotContain("note", text);
    }

    // ---- API-17 (hardening)
    [Fact]
    public async Task Production_WithEqualConnectionStrings_DoesNotStart()
    {
        const string same = "Server=localhost;Database=Nexus;User ID=nexus_app;Password=host-test-only-1;Connect Timeout=5";
        using var factory = new NexusApiFactory { EnvironmentName = "Production" };
        factory.Settings["ConnectionStrings:NexusApp"] = same;
        factory.Settings["ConnectionStrings:NexusOps"] = same;

        var exception = await Record.ExceptionAsync(() => Task.Run(() => factory.CreateClient()));

        Assert.NotNull(exception);
        var messages = new List<string>();
        for (var e = exception; e is not null; e = e.InnerException) messages.Add(e.Message);
        Assert.Contains(messages, m => m.Contains("must be different", StringComparison.Ordinal));
    }
}
