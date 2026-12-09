using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NexusCommerce.Api.Authentication;
using NexusCommerce.Api.Binding;
using NexusCommerce.Api.Configuration;
using NexusCommerce.Api.Errors;
using NexusCommerce.Api.Health;
using NexusCommerce.Application.Abstractions.Identity;

namespace NexusCommerce.Api.DependencyInjection;

public static class ApiServiceCollectionExtensions
{
    /// <summary>
    /// Api registrations. OpenAPI is added by AddNexusOpenApi (S-13). Options use the application's
    /// IConfiguration and are validated at startup (framework fail-fast).
    /// </summary>
    public static IServiceCollection AddNexusApi(this IServiceCollection services)
    {
        services.AddControllers(options =>
        {
            options.ModelBinderProviders.Insert(0, new IdempotencyKeyModelBinderProvider());
            options.ModelBinderProviders.Insert(1, new PagedRequestModelBinderProvider());
        })
            .ConfigureApiBehaviorOptions(options =>
                options.InvalidModelStateResponseFactory = ValidationProblem.FromModelState)
            .AddJsonOptions(options =>
            {
                var json = options.JsonSerializerOptions;
                json.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
                json.UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow;
                json.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
            });

        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.AddAuthentication(UnconfiguredAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, UnconfiguredAuthenticationHandler>(
                UnconfiguredAuthenticationHandler.SchemeName, _ => { });
        services.AddAuthorization(AuthorizationPolicies.Register);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, CurrentUserAccessor>();

        // Our CorsOptions (NexusCommerce.Api.Configuration), not the framework class of the same name.
        services.AddSingleton<IValidateOptions<NexusCommerce.Api.Configuration.CorsOptions>, CorsOptionsValidator>();
        services.AddOptions<NexusCommerce.Api.Configuration.CorsOptions>()
            .BindConfiguration(NexusCommerce.Api.Configuration.CorsOptions.SectionName)
            .ValidateOnStart();
        services.AddCors();
        services.Replace(ServiceDescriptor.Singleton<
            Microsoft.AspNetCore.Cors.Infrastructure.ICorsPolicyProvider, FrontendCorsPolicyProvider>());

        services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();
        services.AddOptions<RateLimitingOptions>()
            .BindConfiguration(RateLimitingOptions.SectionName)
            .ValidateOnStart();
        services.AddNexusRateLimiting();

        services.AddHealthChecks()
            .AddCheck<LiveCheck>("live", tags: new[] { HealthTags.Live })
            .AddCheck<DatabaseReadinessCheck>("database", tags: new[] { HealthTags.Ready })
            .AddCheck<PrincipalSignatureCheck>("principal-signature", tags: new[] { HealthTags.Ready });

        return services;
    }
}
