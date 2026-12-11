using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using NexusCommerce.Application.Abstractions.Diagnostics;
using NexusCommerce.Application.Abstractions.Ids;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Application.DependencyInjection;
using NexusCommerce.Infrastructure.DependencyInjection;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class InfrastructureConfigurationTests
{
    private static ServiceCollection Build(params (string Key, string Value)[] extra)
    {
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:NexusApp"] = "Server=localhost;Database=Nexus;User ID=nexus_app;Password=unit-test-only-1",
            ["ConnectionStrings:NexusOps"] = "Server=localhost;Database=Nexus;User ID=nexus_ops;Password=unit-test-only-2",
            ["Nexus:EnvironmentName"] = "Testing"
        };
        foreach (var (key, value) in extra) settings[key] = value;

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddNexusInfrastructure(configuration);
        return services;
    }

    // ---- F-03
    [Fact]
    public void DatabaseSection_IsBound_AndChangesTheEffectiveOptions()
    {
        var services = Build(
            ("Database:CommandTimeoutSeconds", "45"),
            ("Database:ConnectTimeoutSeconds", "20"),
            ("Database:RetryMaxAttempts", "3"));
        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        Assert.Equal(45, options.CommandTimeoutSeconds);
        Assert.Equal(20, options.ConnectTimeoutSeconds);
        Assert.Equal(3, options.RetryMaxAttempts);
    }

    [Fact]
    public void ConfiguredConnectTimeout_ReachesTheEffectiveConnectionString()
    {
        using var provider = Build(("Database:ConnectTimeoutSeconds", "20")).BuildServiceProvider();

        var normalizer = provider.GetRequiredService<ConnectionStringNormalizer>();

        Assert.True(normalizer.GetEffectiveConnectionString(DbPrincipal.App).TryGetValue(out var connectionString));
        Assert.Equal(20, new SqlConnectionStringBuilder(connectionString).ConnectTimeout);
    }

    [Fact]
    public void WhenNothingIsConfigured_TheDefaultsApply()
    {
        using var provider = Build().BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        Assert.Equal(30, options.CommandTimeoutSeconds);
        Assert.Equal(15, options.ConnectTimeoutSeconds);
        Assert.Equal(5, options.RetryMaxAttempts);
    }

    [Fact]
    public void OutOfRangeConfiguredValue_IsSeenByTheValidator_AndStopsStartup()
    {
        using var provider = Build(("Database:CommandTimeoutSeconds", "999")).BuildServiceProvider();

        var exception = Assert.Throws<OptionsValidationException>(
            () => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value);

        Assert.Contains("CommandTimeoutSeconds", exception.Message);
    }

    [Fact]
    public void ConnectionStrings_AreNotReadFromTheDatabaseSection()
    {
        using var provider = Build(("Database:AppConnectionString", "Server=evil;Password=x")).BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<DatabaseOptions>>().Value;

        Assert.Contains("nexus_app", options.AppConnectionString);
    }

    // ---- F-06
    [Fact]
    public void AddNexusApplication_RegistersNothing_AndDoesNotDuplicateInfrastructureServices()
    {
        var services = Build();
        var before = services.Count;

        services.AddNexusApplication();

        Assert.Equal(before, services.Count);
        Assert.Single(services.Where(d => d.ServiceType == typeof(IIdGenerator)));
        Assert.Single(services.Where(d => d.ServiceType == typeof(TimeProvider)));
    }

    // ---- F-07
    [Fact]
    public void CorrelationContext_IsOneScopedInstance_ReadAndWrittenThroughSeparateInterfaces()
    {
        using var provider = Build().BuildServiceProvider();
        using var scope = provider.CreateScope();

        var reader = scope.ServiceProvider.GetRequiredService<ICorrelationContext>();
        var setter = scope.ServiceProvider.GetRequiredService<ICorrelationIdSetter>();
        setter.Set("corr-0001-abcd");

        Assert.Equal("corr-0001-abcd", reader.CorrelationId);
        Assert.Same(reader, scope.ServiceProvider.GetRequiredService<CorrelationContext>());
    }

    [Fact]
    public void CorrelationContext_DiffersPerScope()
    {
        using var provider = Build().BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        first.ServiceProvider.GetRequiredService<ICorrelationIdSetter>().Set("corr-first-001");

        Assert.Equal(string.Empty, second.ServiceProvider.GetRequiredService<ICorrelationContext>().CorrelationId);
    }
}
