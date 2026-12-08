using Microsoft.Data.SqlClient;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ConnectionStringNormalizerTests
{
    private const string Dirty =
        "Server=localhost;Database=NexusCommerce_Dev;User ID=nexus_app;Password=unit-test-only-1;" +
        "Enlist=true;MultipleActiveResultSets=true;Connect Timeout=3";

    private static SqlConnectionStringBuilder Parse(Result<string> result)
    {
        Assert.True(result.TryGetValue(out var value));
        return new SqlConnectionStringBuilder(value);
    }

    // U-27
    [Theory]
    [InlineData(DbPrincipal.App, "NexusCommerce.App")]
    [InlineData(DbPrincipal.Ops, "NexusCommerce.Ops")]
    public void Build_ForcesEnlistMarsApplicationNameAndTimeout(DbPrincipal principal, string expectedName)
    {
        var builder = Parse(ConnectionStringNormalizer.Build(Dirty, principal, 20));

        Assert.False(builder.Enlist);
        Assert.False(builder.MultipleActiveResultSets);
        Assert.Equal(expectedName, builder.ApplicationName);
        Assert.Equal(20, builder.ConnectTimeout);
    }

    [Fact]
    public void Build_OverridesConfiguredApplicationName()
    {
        var raw = Dirty + ";Application Name=SomethingElse";

        var builder = Parse(ConnectionStringNormalizer.Build(raw, DbPrincipal.App, 15));

        Assert.Equal("NexusCommerce.App", builder.ApplicationName);
    }

    [Fact]
    public void Build_KeepsOtherSettings()
    {
        var builder = Parse(ConnectionStringNormalizer.Build(Dirty, DbPrincipal.App, 15));

        Assert.Equal("localhost", builder.DataSource);
        Assert.Equal("NexusCommerce_Dev", builder.InitialCatalog);
        Assert.Equal("nexus_app", builder.UserID);
        Assert.Equal("unit-test-only-1", builder.Password);
        Assert.True(builder.Pooling);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Build_MissingString_Fails(string? raw)
    {
        var result = ConnectionStringNormalizer.Build(raw, DbPrincipal.App, 15);

        Assert.True(result.IsFailure);
        Assert.Equal("Database.ConnectionStringInvalid", result.Error.Code);
    }

    [Fact]
    public void Build_InvalidString_FailsWithoutEchoingIt()
    {
        var result = ConnectionStringNormalizer.Build("bad;Password=unit-test-only-9;;=", DbPrincipal.App, 15);

        Assert.True(result.IsFailure);
        Assert.DoesNotContain("unit-test-only", result.Error.Message);
    }

    [Fact]
    public void Build_UnknownPrincipal_Fails()
    {
        var result = ConnectionStringNormalizer.Build(Dirty, (DbPrincipal)99, 15);

        Assert.True(result.IsFailure);
        Assert.Equal("Common.Unexpected", result.Error.Code);
    }

    [Fact]
    public void Build_NegativeTimeout_FailsInsteadOfThrowing()
    {
        var result = ConnectionStringNormalizer.Build(Dirty, DbPrincipal.App, -1);

        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Instance_ReturnsEffectiveStringPerPrincipal()
    {
        var options = new DatabaseOptions
        {
            AppConnectionString = Dirty,
            OpsConnectionString = Dirty.Replace("nexus_app", "nexus_ops"),
            ConnectTimeoutSeconds = 25
        };
        var normalizer = new ConnectionStringNormalizer(Microsoft.Extensions.Options.Options.Create(options));

        var app = Parse(normalizer.GetEffectiveConnectionString(DbPrincipal.App));
        var ops = Parse(normalizer.GetEffectiveConnectionString(DbPrincipal.Ops));

        Assert.Equal("nexus_app", app.UserID);
        Assert.Equal("NexusCommerce.App", app.ApplicationName);
        Assert.Equal("nexus_ops", ops.UserID);
        Assert.Equal("NexusCommerce.Ops", ops.ApplicationName);
        Assert.Equal(25, app.ConnectTimeout);
        Assert.True(normalizer.GetEffectiveConnectionString((DbPrincipal)42).IsFailure);
    }

    [Fact]
    public void TryParse_ReturnsNullForGarbage()
    {
        Assert.Null(ConnectionStringNormalizer.TryParse(null));
        Assert.Null(ConnectionStringNormalizer.TryParse("not valid"));
        Assert.NotNull(ConnectionStringNormalizer.TryParse("Server=x;Database=y"));
    }
}


