using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using NexusCommerce.Api.Configuration;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class CorsOptionsTests
{
    private static readonly CorsOptionsValidator Validator = new();

    private static ValidateOptionsResult Validate(params string[] origins) =>
        Validator.Validate(null, new CorsOptions { AllowedOrigins = origins });

    // U-18
    [Fact]
    public void Wildcard_IsInvalid() => Assert.True(Validate("*").Failed);

    [Fact]
    public void WildcardInsideAnOrigin_IsInvalid() => Assert.True(Validate("https://*.example.com").Failed);

    [Fact]
    public void Empty_IsValid_MeaningNoOrigins() => Assert.True(Validate().Succeeded);

    [Theory]
    [InlineData("https://app.example.com")]
    [InlineData("http://localhost:4200")]
    [InlineData("https://app.example.com:8443")]
    public void ExactOrigins_AreValid(string origin) => Assert.True(Validate(origin).Succeeded);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("app.example.com")]
    [InlineData("https://app.example.com/")]
    [InlineData("https://app.example.com/path")]
    [InlineData("https://App.Example.com")]
    [InlineData("ftp://app.example.com")]
    [InlineData("https://user@app.example.com")]
    public void NotAnExactOrigin_IsInvalid(string origin) => Assert.True(Validate(origin).Failed);

    [Fact]
    public async Task Policy_WithNoOrigins_AllowsNoOrigin()
    {
        var provider = new FrontendCorsPolicyProvider(Options.Create(new CorsOptions()));

        var policy = await provider.GetPolicyAsync(new DefaultHttpContext(), CorsOptions.PolicyName);

        Assert.NotNull(policy);
        Assert.Empty(policy!.Origins);
        Assert.False(policy.AllowAnyOrigin);
        Assert.False(policy.SupportsCredentials);
    }

    [Fact]
    public async Task Policy_UsesTheConfiguredOriginsAndHeaders()
    {
        var provider = new FrontendCorsPolicyProvider(
            Options.Create(new CorsOptions { AllowedOrigins = new[] { "https://app.example.com" } }));

        var policy = await provider.GetPolicyAsync(new DefaultHttpContext(), CorsOptions.PolicyName);

        Assert.Equal(new[] { "https://app.example.com" }, policy!.Origins);
        Assert.Contains("Idempotency-Key", policy.Headers);
        Assert.Contains("Idempotent-Replayed", policy.ExposedHeaders);
        Assert.Contains("PATCH", policy.Methods);
        Assert.False(policy.SupportsCredentials);
    }

    [Fact]
    public async Task UnknownPolicyName_ReturnsNull() =>
        Assert.Null(await new FrontendCorsPolicyProvider(Options.Create(new CorsOptions()))
            .GetPolicyAsync(new DefaultHttpContext(), "Other"));

    [Theory]
    [InlineData(0, 60, false)]
    [InlineData(1, 60, true)]
    [InlineData(100_001, 60, false)]
    [InlineData(10, 0, false)]
    [InlineData(10, 3601, false)]
    [InlineData(10, 3600, true)]
    public void RateLimitingOptions_Ranges(int limit, int window, bool valid)
    {
        var options = new RateLimitingOptions { AnonymousPermitLimit = limit, AnonymousWindowSeconds = window };

        Assert.Equal(valid, new RateLimitingOptionsValidator().Validate(null, options).Succeeded);
    }
}



