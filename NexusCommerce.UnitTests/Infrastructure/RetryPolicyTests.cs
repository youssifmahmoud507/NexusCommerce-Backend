using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

//[Trait("Layer", "Unit")]
//[Trait("Module", "Foundation")]
//public class RetryPolicyTests
//{
//    private const string Justification = "TEST ONLY: bounded repeatable cleanup; evidence in test";

//    private sealed class Script
//    {
//        private readonly AttemptResult[] _results;
//        public int Calls { get; private set; }
//        public List<CancellationToken> Tokens { get; } = new();

//        public Script(params AttemptResult[] results) => _results = results;

//        public Task<AttemptResult> Run(CancellationToken ct)
//        {
//            Tokens.Add(ct);
//            var result = _results[Math.Min(Calls, _results.Length - 1)];
//            Calls++;
//            return Task.FromResult(result);
//        }
//    }

//    private static AttemptResult Deadlock() => Failed(1205, DatabaseErrors.DeadlockVictim);

//    // U-15
//    [Fact]
//    public async Task DefaultCall_1205_IsNotRetried_ReturnsDeadlockVictim()
//    {
//        var delay = new FakeDelay();
//        var script = new Script(Deadlock());

//        var run = await Policy(delay).RunAsync(Call(), script.Run, CancellationToken.None);

//        Assert.Equal(1, run.Attempts);
//        Assert.Equal(1, script.Calls);
//        Assert.Empty(delay.Delays);
//        Assert.Equal("Database.DeadlockVictim", run.Outcome.Error.Code);
//    }

//    [Fact]
//    public async Task Retryable_SuccessFirst_RunsOnce()
//    {
//        var delay = new FakeDelay();
//        var script = new Script(Success());

//        var run = await Policy(delay).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.True(run.Outcome.IsSuccess);
//        Assert.Equal(1, run.Attempts);
//        Assert.Empty(delay.Delays);
//    }

//    [Fact]
//    public async Task Retryable_1205Twice_ThenSuccess_UsesTwoDelays()
//    {
//        var delay = new FakeDelay();
//        var script = new Script(Deadlock(), Deadlock(), Success());

//        var run = await Policy(delay).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.True(run.Outcome.IsSuccess);
//        Assert.Equal(3, run.Attempts);
//        Assert.Equal(2, delay.Delays.Count);
//    }

//    [Fact]
//    public async Task Retryable_1205Always_ExhaustsAfterFiveAttempts()
//    {
//        var delay = new FakeDelay();
//        var script = new Script(Deadlock());

//        var run = await Policy(delay).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.Equal(5, run.Attempts);
//        Assert.Equal(4, delay.Delays.Count);
//        Assert.Equal("Database.DeadlockExhausted", run.Outcome.Error.Code);
//        Assert.Equal(ErrorType.Unavailable, run.Outcome.Error.Type);
//    }

//    [Fact]
//    public async Task MaxAttempts_FollowsConfiguration()
//    {
//        var script = new Script(Deadlock());

//        var run = await Policy(new FakeDelay(), maxAttempts: 2)
//            .RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.Equal(2, run.Attempts);
//    }

//    [Theory]
//    [InlineData(null)]
//    [InlineData("")]
//    [InlineData("   ")]
//    public async Task Retryable_WithoutJustification_RunsNothing(string? justification)
//    {
//        var script = new Script(Success());

//        var run = await Policy(new FakeDelay()).RunAsync(Call(true, justification), script.Run, CancellationToken.None);

//        Assert.True(run.Outcome.IsFailure);
//        Assert.Equal("Common.Unexpected", run.Outcome.Error.Code);
//        Assert.Equal(0, run.Attempts);
//        Assert.Equal(0, script.Calls);
//    }

//    [Theory]
//    [InlineData(51130)]
//    [InlineData(52214)]
//    [InlineData(229)]
//    [InlineData(-2)]
//    [InlineData(547)]
//    [InlineData(10054)]
//    public async Task OtherErrors_AreNeverRetried_EvenWhenRetryable(int number)
//    {
//        var delay = new FakeDelay();
//        var script = new Script(Failed(number, DatabaseErrors.Unexpected));

//        var run = await Policy(delay).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.Equal(1, run.Attempts);
//        Assert.Equal(1, script.Calls);
//        Assert.Empty(delay.Delays);
//    }

//    [Fact]
//    public async Task CanceledToken_StartsNothing()
//    {
//        using var cts = new CancellationTokenSource();
//        cts.Cancel();
//        var script = new Script(Success());

//        var run = await Policy(new FakeDelay()).RunAsync(Call(true, Justification), script.Run, cts.Token);

//        Assert.Equal("Common.Cancelled", run.Outcome.Error.Code);
//        Assert.Equal(0, script.Calls);
//    }

//    [Fact]
//    public async Task CancelDuringDelay_StopsWithCancelled()
//    {
//        var delay = new FakeDelay { CancelOnDelay = true };
//        var script = new Script(Deadlock());

//        var run = await Policy(delay).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.Equal("Common.Cancelled", run.Outcome.Error.Code);
//        Assert.Equal(1, run.Attempts);
//        Assert.Single(delay.Delays);
//    }

//    [Fact]
//    public async Task AttemptReportingCancellation_IsNotRetried()
//    {
//        var delay = new FakeDelay();
//        var script = new Script(new AttemptResult(Result.Failure<ProcedureResult>(DatabaseErrors.Cancelled), null));

//        var run = await Policy(delay).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        Assert.Equal(1, run.Attempts);
//        Assert.Empty(delay.Delays);
//    }

//    [Fact]
//    public async Task EveryAttempt_ReceivesTheSameToken()
//    {
//        using var cts = new CancellationTokenSource();
//        var script = new Script(Deadlock(), Success());

//        await Policy(new FakeDelay()).RunAsync(Call(true, Justification), script.Run, cts.Token);

//        Assert.All(script.Tokens, t => Assert.Equal(cts.Token, t));
//        Assert.Equal(2, script.Tokens.Count);
//    }

//    [Theory]
//    [InlineData(1, 50)]
//    [InlineData(2, 100)]
//    [InlineData(3, 200)]
//    [InlineData(4, 250)]
//    [InlineData(10, 250)]
//    public void BaseDelay_IsCappedExponential(int failures, int expected) =>
//        Assert.Equal(expected, RetryPolicy.BaseDelayMilliseconds(failures));

//    [Fact]
//    public async Task Delays_AreBasePlusJitterUpTo25Ms()
//    {
//        var delay = new FakeDelay();
//        var script = new Script(Deadlock(), Deadlock(), Deadlock(), Deadlock(), Success());

//        await Policy(delay, maxAttempts: 6).RunAsync(Call(true, Justification), script.Run, CancellationToken.None);

//        var expectedBase = new[] { 50, 100, 200, 250 };
//        Assert.Equal(4, delay.Delays.Count);
//        for (var i = 0; i < 4; i++)
//        {
//            Assert.InRange(delay.Delays[i].TotalMilliseconds, expectedBase[i], expectedBase[i] + 25);
//        }
//    }
//}

