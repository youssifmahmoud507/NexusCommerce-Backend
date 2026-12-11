using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NexusCommerce.Application.Abstractions.Diagnostics;
using NexusCommerce.Application.Abstractions.Ids;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.Infrastructure.Ids;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence;
using NexusCommerce.Infrastructure.Persistence.Connections;
using NexusCommerce.Infrastructure.Persistence.Interceptors;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    // Never reachable with a valid configuration: startup validation stops the host first.
    private const string UnconfiguredConnectionString = "Server=.;Database=NexusUnconfigured;Connect Timeout=5";

    public static IServiceCollection AddNexusInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IIdGenerator, UuidV7IdGenerator>();

        // Options: configuration + fail-fast validation at startup (framework behavior).
        services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();
        services.AddOptions<DatabaseOptions>()
            .Configure(options =>
            {
                // F-03: the Database:* section (timeouts, retry attempts) is bound again.
                configuration.GetSection(DatabaseOptions.SectionName).Bind(options);

                // The connection strings and the environment never come from the Database section.
                options.AppConnectionString = configuration.GetConnectionString("NexusApp");
                options.OpsConnectionString = configuration.GetConnectionString("NexusOps");
                options.EnvironmentName = ResolveEnvironment(configuration);
            })
            .ValidateOnStart();

        services.AddSingleton<ConnectionStringNormalizer>();
        services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();

        services.AddDbContext<NexusAppDbContext>((provider, builder) => ConfigureContext(provider, builder, DbPrincipal.App));
        services.AddDbContext<NexusOpsDbContext>((provider, builder) => ConfigureContext(provider, builder, DbPrincipal.Ops));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IOpsUnitOfWork, OpsUnitOfWork>();

        services.AddSingleton(provider => new SqlErrorCatalog(provider.GetServices<ISqlErrorMap>()));
        services.AddSingleton<SqlErrorTranslator>();
        services.AddSingleton<IDelayProvider, TaskDelayProvider>();
        services.AddSingleton<RetryPolicy>();
        services.AddSingleton<ProcedureExecutor>();
        services.AddHostedService<SqlErrorCatalogStartupCheck>();
        services.AddHostedService<StartupOptionsReport>();

        // One scoped instance, visible through the read interface and the write interface.
        services.AddScoped<CorrelationContext>();
        services.AddScoped<ICorrelationContext>(provider => provider.GetRequiredService<CorrelationContext>());
        services.AddScoped<ICorrelationIdSetter>(provider => provider.GetRequiredService<CorrelationContext>());

        services.AddSingleton<IDatabaseProbe, DatabaseProbe>();
        return services;
    }

    private static void ConfigureContext(IServiceProvider provider, DbContextOptionsBuilder builder, DbPrincipal principal)
    {
        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
        var normalizer = provider.GetRequiredService<ConnectionStringNormalizer>();
        var connectionString = normalizer.GetEffectiveConnectionString(principal).GetValueOrDefault(UnconfiguredConnectionString);

        // No EF retry strategy is enabled (decision F-08).
        builder.UseSqlServer(connectionString, sql => sql.CommandTimeout(options.CommandTimeoutSeconds));
        builder.AddInterceptors(new WritableEntityInterceptor(
            principal, provider.GetRequiredService<ILogger<WritableEntityInterceptor>>()));
    }

    private static string ResolveEnvironment(IConfiguration configuration) =>
        configuration["Nexus:EnvironmentName"]
        ?? configuration["ASPNETCORE_ENVIRONMENT"]
        ?? configuration["DOTNET_ENVIRONMENT"]
        ?? "Production";
}
