using Microsoft.Data.SqlClient;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class DbConnectionFactoryTests
{
    private static DbConnectionFactory CreateFactory(string? app, string? ops)
    {
        var options = new DatabaseOptions { AppConnectionString = app, OpsConnectionString = ops };
        var normalizer = new ConnectionStringNormalizer(Microsoft.Extensions.Options.Options.Create(options));
        return new DbConnectionFactory(normalizer);
    }

    private const string App = "Server=localhost;Database=Nexus;User ID=nexus_app;Password=unit-test-only-1;Enlist=true";
    private const string Ops = "Server=localhost;Database=Nexus;User ID=nexus_ops;Password=unit-test-only-2";

    [Fact]
    public void Create_ReturnsUnopenedConnectionPerPrincipal()
    {
        var factory = CreateFactory(App, Ops);

        Assert.True(factory.Create(DbPrincipal.App).TryGetValue(out var app));
        Assert.True(factory.Create(DbPrincipal.Ops).TryGetValue(out var ops));
        using (app)
        using (ops)
        {
            Assert.Equal(System.Data.ConnectionState.Closed, app.State);
            Assert.Equal(System.Data.ConnectionState.Closed, ops.State);
            Assert.Equal("NexusCommerce.App", new SqlConnectionStringBuilder(app.ConnectionString).ApplicationName);
            Assert.Equal("NexusCommerce.Ops", new SqlConnectionStringBuilder(ops.ConnectionString).ApplicationName);
            Assert.False(new SqlConnectionStringBuilder(app.ConnectionString).Enlist);
        }
    }

    [Fact]
    public void Create_ReturnsANewInstanceEachTime()
    {
        var factory = CreateFactory(App, Ops);

        Assert.True(factory.Create(DbPrincipal.App).TryGetValue(out var first));
        Assert.True(factory.Create(DbPrincipal.App).TryGetValue(out var second));
        using (first)
        using (second)
        {
            Assert.NotSame(first, second);
        }
    }

    [Fact]
    public void Create_WithMissingString_ReturnsFailure()
    {
        var factory = CreateFactory(null, Ops);

        var app = factory.Create(DbPrincipal.App);
        var ops = factory.Create(DbPrincipal.Ops);

        Assert.True(app.IsFailure);
        Assert.Equal("Database.ConnectionStringInvalid", app.Error.Code);
        Assert.True(ops.IsSuccess);
        if (ops.TryGetValue(out var connection)) connection.Dispose();
    }

    [Fact]
    public void Create_UnknownPrincipal_ReturnsFailure() =>
        Assert.True(CreateFactory(App, Ops).Create((DbPrincipal)7).IsFailure);
}


