using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class DatabaseOptionsValidatorTests
{
    private const string AppString = "Server=localhost;Database=NexusCommerce_Dev;User ID=nexus_app;Password=unit-test-only-1;Encrypt=True";
    private const string OpsString = "Server=localhost;Database=NexusCommerce_Dev;User ID=nexus_ops;Password=unit-test-only-2;Encrypt=True";

    private static readonly DatabaseOptionsValidator Validator = new();

    private static DatabaseOptions Valid(string environment = "Production") => new()
    {
        AppConnectionString = AppString,
        OpsConnectionString = OpsString,
        EnvironmentName = environment
    };

    // U-17
    [Fact]
    public void Valid_Options_Succeed() =>
        Assert.True(Validator.Validate(null, Valid()).Succeeded);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void MissingAppString_Fails(string? value)
    {
        var options = Valid();
        options.AppConnectionString = value;

        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("NexusApp") && f.Contains("missing"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void MissingOpsString_Fails(string? value)
    {
        var options = Valid();
        options.OpsConnectionString = value;

        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("NexusOps") && f.Contains("missing"));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    [InlineData("Staging")]
    public void EqualStrings_OutsideTesting_Fail(string environment)
    {
        var options = Valid(environment);
        options.OpsConnectionString = "  " + AppString.ToUpperInvariant() + " ";

        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("must be different"));
    }

    [Fact]
    public void EqualStrings_InTesting_Pass()
    {
        var options = Valid("Testing");
        options.OpsConnectionString = AppString;

        Assert.True(Validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(300, true)]
    [InlineData(301, false)]
    public void CommandTimeout_Range(int seconds, bool valid)
    {
        var options = Valid();
        options.CommandTimeoutSeconds = seconds;

        Assert.Equal(valid, Validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public void ConnectTimeout_Range(int seconds, bool valid)
    {
        var options = Valid();
        options.ConnectTimeoutSeconds = seconds;

        Assert.Equal(valid, Validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(10, true)]
    [InlineData(11, false)]
    public void RetryMaxAttempts_Range(int attempts, bool valid)
    {
        var options = Valid();
        options.RetryMaxAttempts = attempts;

        Assert.Equal(valid, Validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData("Production", false)]
    [InlineData("Staging", false)]
    [InlineData("Development", true)]
    [InlineData("Testing", true)]
    public void TrustServerCertificate_OnlyInDevelopmentAndTesting(string environment, bool valid)
    {
        var options = Valid(environment);
        options.AppConnectionString = AppString + ";TrustServerCertificate=True";

        Assert.Equal(valid, Validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void InvalidSyntax_Fails()
    {
        var options = Valid();
        options.AppConnectionString = "this is not a connection string";

        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        Assert.Contains(result.Failures!, f => f.Contains("not a valid connection string"));
    }

    [Fact]
    public void FailureMessages_NeverLeakSecrets()
    {
        var options = Valid("Production");
        options.AppConnectionString = AppString + ";TrustServerCertificate=True";
        options.OpsConnectionString = "garbage;Password=unit-test-only-2;;;=";

        var result = Validator.Validate(null, options);

        Assert.True(result.Failed);
        var all = string.Join(" | ", result.Failures!);
        Assert.DoesNotContain("unit-test-only", all);
        Assert.DoesNotContain("nexus_app", all);
        Assert.DoesNotContain("localhost", all);
    }

    [Fact]
    public void AllProblems_AreReportedTogether()
    {
        var options = new DatabaseOptions { CommandTimeoutSeconds = 0, ConnectTimeoutSeconds = 0, RetryMaxAttempts = 0 };

        var result = Validator.Validate(null, options);

        Assert.True(result.Failures!.Count() >= 5);
    }
}


