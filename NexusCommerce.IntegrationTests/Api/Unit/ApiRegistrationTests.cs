using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexusCommerce.Api.Authentication;
using NexusCommerce.Api.Configuration;
using NexusCommerce.Api.DependencyInjection;
using NexusCommerce.Api.Errors;
using NexusCommerce.Application.Abstractions.Identity;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ApiRegistrationTests
{
    public enum SampleKind { PartialRefund, FullRefund }

    public sealed record Sample(SampleKind Kind, decimal Amount, Guid Id, DateTime At, string? Note);

    private static ServiceCollection Build()
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddNexusApi();
        return services;
    }

    [Fact]
    public void Registers_CurrentUser_AsScoped_AndTheExceptionHandler()
    {
        var services = Build();

        Assert.Equal(ServiceLifetime.Scoped, services.Single(d => d.ServiceType == typeof(ICurrentUser)).Lifetime);
        Assert.Equal(typeof(CurrentUserAccessor), services.Single(d => d.ServiceType == typeof(ICurrentUser)).ImplementationType);
        Assert.Contains(services, d => d.ServiceType == typeof(IExceptionHandler) &&
                                       d.ImplementationType == typeof(GlobalExceptionHandler));
    }

    [Fact]
    public async Task Policies_AreRegistered()
    {
        using var provider = Build().BuildServiceProvider();
        var policies = provider.GetRequiredService<IAuthorizationPolicyProvider>();

        foreach (var name in new[]
                 {
                     PolicyNames.Authenticated, PolicyNames.Admin, PolicyNames.Finance, PolicyNames.Support,
                     PolicyNames.Inspector, PolicyNames.AdminOrSupport, PolicyNames.FinanceOrAdmin
                 })
        {
            Assert.NotNull(await policies.GetPolicyAsync(name));
        }
    }

    [Fact]
    public void DefaultOptions_AreValid_AndCorsIsEmptyByDefault()
    {
        using var provider = Build().BuildServiceProvider();

        Assert.Empty(provider.GetRequiredService<IOptions<CorsOptions>>().Value.AllowedOrigins);
        Assert.Equal(60, provider.GetRequiredService<IOptions<RateLimitingOptions>>().Value.AnonymousPermitLimit);
    }

    // ---- API-15 at unit level
    private static JsonSerializerOptions Json()
    {
        var provider = Build().BuildServiceProvider();
        return provider.GetRequiredService<IOptions<JsonOptions>>().Value.JsonSerializerOptions;
    }

    [Fact]
    public void Json_Serialization_FollowsTheContract()
    {
        var id = Guid.Parse("6F1D0C52-0000-4000-8000-00000000ABCD");
        var sample = new Sample(SampleKind.PartialRefund, 12.5m, id, new DateTime(2026, 12, 8, 7, 0, 0, 345, DateTimeKind.Utc), null);

        var text = JsonSerializer.Serialize(sample, Json());

        Assert.Contains("\"kind\":\"PartialRefund\"", text);
        Assert.Contains("\"amount\":12.5", text);
        Assert.Contains("\"id\":\"6f1d0c52-0000-4000-8000-00000000abcd\"", text);
        Assert.Contains("2026-12-08T07:00:00.345Z", text);
        Assert.DoesNotContain("note", text);
    }

    [Fact]
    public void Json_UnknownMember_IsRejected() =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Sample>(
            "{\"kind\":\"FullRefund\",\"amount\":1,\"id\":\"6f1d0c52-0000-4000-8000-00000000abcd\",\"at\":\"2026-01-01T00:00:00Z\",\"extra\":1}",
            Json()));

    [Fact]
    public void Json_IntegerEnum_IsRejected() =>
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<Sample>(
            "{\"kind\":1,\"amount\":1,\"id\":\"6f1d0c52-0000-4000-8000-00000000abcd\",\"at\":\"2026-01-01T00:00:00Z\"}",
            Json()));

    [Fact]
    public void Json_EnumByName_IsAccepted()
    {
        var sample = JsonSerializer.Deserialize<Sample>(
            "{\"kind\":\"FullRefund\",\"amount\":3,\"id\":\"6f1d0c52-0000-4000-8000-00000000abcd\",\"at\":\"2026-01-01T00:00:00Z\"}",
            Json());

        Assert.Equal(SampleKind.FullRefund, sample!.Kind);
        Assert.Equal(DateTimeKind.Utc, sample.At.Kind);
    }
}



