using Microsoft.Extensions.Logging;
using NexusCommerce.Infrastructure.DependencyInjection;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Procedures;
using static NexusCommerce.UnitTests.Infrastructure.ProcedureTestSupport;
namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ObservabilityTests
{
    [Fact]
    public async Task Retry_IsLogged_AsProcedureRetry()
    {
        var logger = new ListLogger<RetryPolicy>();
        var policy = new RetryPolicy(
            new FakeDelay(),
            Microsoft.Extensions.Options.Options.Create(new DatabaseOptions { RetryMaxAttempts = 3 }),
            logger);
        var results = new Queue<AttemptResult>(new[] { Failed(1205, DatabaseErrors.DeadlockVictim), Success() });

        var run = await policy.RunAsync(
            Call(true, "TEST ONLY: justification"), _ => Task.FromResult(results.Dequeue()), CancellationToken.None);

        Assert.True(run.Outcome.IsSuccess);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal("Procedure.Retry", entry.Event.Name);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("dbo.usp_Test", entry.Message);
    }

    [Fact]
    public async Task FailedProcedure_IsLogged_AsProcedureFailed()
    {
        var logger = new ListLogger<ProcedureExecutor>();
        var executor = new ProcedureExecutor(
            new CountingFactory(),
            new SqlErrorTranslator(new SqlErrorCatalog(Array.Empty<ISqlErrorMap>())),
            Policy(new FakeDelay()),
            Microsoft.Extensions.Options.Options.Create(new DatabaseOptions()),
            logger);

        await executor.ExecuteAsync(Call(), CancellationToken.None);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("Procedure.Failed", entry.Event.Name);
        Assert.Equal(LogLevel.Error, entry.Level);
    }

    [Fact]
    public async Task StartupReport_LogsTheEvent_WithoutConnectionStrings()
    {
        var logger = new ListLogger<StartupOptionsReport>();
        var options = Microsoft.Extensions.Options.Options.Create(new DatabaseOptions
        {
            AppConnectionString = "Server=x;Password=secret-password-1",
            OpsConnectionString = "Server=y;Password=secret-password-2",
            EnvironmentName = "Testing"
        });

        await new StartupOptionsReport(options, logger).StartAsync(CancellationToken.None);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("Startup.OptionsValidated", entry.Event.Name);
        Assert.Contains("Testing", entry.Message);
        Assert.DoesNotContain("secret-password", entry.Message);
    }
}
