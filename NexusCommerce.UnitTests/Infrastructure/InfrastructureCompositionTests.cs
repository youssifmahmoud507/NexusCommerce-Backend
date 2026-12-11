using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using NexusCommerce.Application.Abstractions.Diagnostics;
using NexusCommerce.Application.Abstractions.Ids;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.DependencyInjection;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Ids;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence;
using NexusCommerce.Infrastructure.Persistence.Connections;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class InfrastructureCompositionTests
{
    private static ServiceCollection Build()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:NexusApp"] = "Server=localhost;Database=Nexus;User ID=nexus_app;Password=unit-test-only-1",
                ["ConnectionStrings:NexusOps"] = "Server=localhost;Database=Nexus;User ID=nexus_ops;Password=unit-test-only-2",
                ["Nexus:EnvironmentName"] = "Testing"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddNexusInfrastructure(configuration);
        return services;
    }

    private static ServiceLifetime Lifetime<T>(ServiceCollection services) =>
        services.Single(d => d.ServiceType == typeof(T)).Lifetime;

    // U-26: nothing here contacts a database
    [Fact]
    public void Singletons_ResolveToTheStatedImplementations()
    {
        var services = Build();
        using var provider = services.BuildServiceProvider();

        Assert.IsType<UuidV7IdGenerator>(provider.GetRequiredService<IIdGenerator>());
        Assert.IsType<DbConnectionFactory>(provider.GetRequiredService<IDbConnectionFactory>());
        Assert.IsType<TaskDelayProvider>(provider.GetRequiredService<IDelayProvider>());
        Assert.NotNull(provider.GetRequiredService<TimeProvider>());
        Assert.NotNull(provider.GetRequiredService<ConnectionStringNormalizer>());
        Assert.NotNull(provider.GetRequiredService<SqlErrorCatalog>());
        Assert.NotNull(provider.GetRequiredService<SqlErrorTranslator>());
        Assert.NotNull(provider.GetRequiredService<RetryPolicy>());
        Assert.NotNull(provider.GetRequiredService<ProcedureExecutor>());

        Assert.Equal(ServiceLifetime.Singleton, Lifetime<IIdGenerator>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<IDbConnectionFactory>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<ProcedureExecutor>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<RetryPolicy>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<SqlErrorTranslator>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<SqlErrorCatalog>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<IDelayProvider>(services));
        Assert.Equal(ServiceLifetime.Singleton, Lifetime<TimeProvider>(services));
    }

    [Fact]
    public void ScopedServices_ResolveInAScope()
    {
        var services = Build();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<UnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.IsType<OpsUnitOfWork>(scope.ServiceProvider.GetRequiredService<IOpsUnitOfWork>());
        Assert.IsType<CorrelationContext>(scope.ServiceProvider.GetRequiredService<ICorrelationContext>());
        Assert.Equal(DbPrincipal.App, scope.ServiceProvider.GetRequiredService<NexusAppDbContext>().Principal);
        Assert.Equal(DbPrincipal.Ops, scope.ServiceProvider.GetRequiredService<NexusOpsDbContext>().Principal);

        Assert.Equal(ServiceLifetime.Scoped, Lifetime<IUnitOfWork>(services));
        Assert.Equal(ServiceLifetime.Scoped, Lifetime<IOpsUnitOfWork>(services));
        Assert.Equal(ServiceLifetime.Scoped, Lifetime<ICorrelationContext>(services));
        Assert.Equal(ServiceLifetime.Scoped, Lifetime<NexusAppDbContext>(services));
        Assert.Equal(ServiceLifetime.Scoped, Lifetime<NexusOpsDbContext>(services));
    }

    [Fact]
    public void ScopedServices_DifferPerScope_SingletonsDoNot()
    {
        using var provider = Build().BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Assert.NotSame(
            first.ServiceProvider.GetRequiredService<IUnitOfWork>(),
            second.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.Same(
            first.ServiceProvider.GetRequiredService<IIdGenerator>(),
            second.ServiceProvider.GetRequiredService<IIdGenerator>());
    }

    [Fact]
    public void DatabaseOptions_AreBoundFromConfiguration()
    {
        using var provider = Build().BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        Assert.Equal("Testing", options.EnvironmentName);
        Assert.Contains("nexus_app", options.AppConnectionString);
        Assert.Contains("nexus_ops", options.OpsConnectionString);
        Assert.Equal(30, options.CommandTimeoutSeconds);
    }

    [Fact]
    public void StartupCheck_IsRegisteredAsHostedService() =>
        Assert.Contains(Build(), d => d.ServiceType == typeof(IHostedService));

    [Fact]
    public void ISqlErrorMap_ImplementationsAreCollectedIntoTheCatalog()
    {
        var services = Build();
        services.AddSingleton<ISqlErrorMap>(new TestMap(new SqlErrorMapping(
            52214, "Test.InvalidKind", NexusCommerce.Domain.SharedKernel.ErrorType.BusinessRule, "m", "TEST ONLY evidence")));
        using var provider = services.BuildServiceProvider();

        Assert.True(provider.GetRequiredService<SqlErrorCatalog>().TryGetMapping(52214, out _));
    }
}



