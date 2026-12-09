using NexusCommerce.Application.Abstractions.Persistence;
using static NexusCommerce.UnitTests.Infrastructure.ProcedureTestSupport;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ProcedureExecutorTests
{
    // U-29 (no-throw version): a canceled token gives a Cancelled failure and never touches the factory
    [Fact]
    public async Task CanceledToken_ReturnsCancelled_AndNeverCreatesAConnection()
    {
        var factory = new CountingFactory();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await Executor(factory).ExecuteAsync(Call(), cts.Token);

        Assert.True(result.IsFailure);
        Assert.Equal("Common.Cancelled", result.Error.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public async Task FactoryFailure_IsReturned_AndNotRetried()
    {
        var factory = new CountingFactory();

        var result = await Executor(factory).ExecuteAsync(Call(true, "TEST ONLY"), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Database.ConnectionStringInvalid", result.Error.Code);
        Assert.Equal(1, factory.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("dbo.usp_X; DROP TABLE dbo.Order")]
    [InlineData("dbo.[usp_X]")]
    [InlineData("dbo.usp X")]
    public async Task UnsafeProcedureName_IsRejectedBeforeAnyConnection(string name)
    {
        var factory = new CountingFactory();
        var call = Call() with { Name = name };

        var result = await Executor(factory).ExecuteAsync(call, CancellationToken.None);

        Assert.Equal("Common.Unexpected", result.Error.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public async Task OverlongProcedureName_IsRejected()
    {
        var factory = new CountingFactory();
        var call = Call() with { Name = "dbo." + new string('a', 300) };

        var result = await Executor(factory).ExecuteAsync(call, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(0, factory.Calls);
    }

    [Theory]
    [InlineData("dbo.usp_CleanupIdempotencyBatch")]
    [InlineData("usp_X")]
    public async Task ValidName_ReachesTheConnectionFactory(string name)
    {
        var factory = new CountingFactory();

        await Executor(factory).ExecuteAsync(Call() with { Name = name }, CancellationToken.None);

        Assert.Equal(1, factory.Calls);
    }

    [Fact]
    public async Task RetryableWithoutJustification_RunsNothing()
    {
        var factory = new CountingFactory();

        var result = await Executor(factory).ExecuteAsync(Call(true, null), CancellationToken.None);

        Assert.Equal("Common.Unexpected", result.Error.Code);
        Assert.Equal(0, factory.Calls);
    }

    [Fact]
    public async Task ExecuteOnce_WithFailingFactory_ReturnsFailureAndNoFault()
    {
        var attempt = await Executor(new CountingFactory()).ExecuteOnceAsync(Call(), CancellationToken.None);

        Assert.True(attempt.Outcome.IsFailure);
        Assert.Null(attempt.Fault);
    }

    [Fact]
    public void DbPrincipal_IsPassedThroughUnchanged()
    {
        var call = Call() with { Principal = DbPrincipal.Ops };

        Assert.Equal(DbPrincipal.Ops, call.Principal);
    }
}

