using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

internal sealed class FakeDelay : IDelayProvider
{
    public List<TimeSpan> Delays { get; } = new();

    public bool CancelOnDelay { get; set; }

    public Task<bool> DelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        Delays.Add(delay);
        return Task.FromResult(!CancelOnDelay);
    }
}



[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class PrincipalSignatureEvaluatorTests
{
    private static PrincipalSignature Sig(bool place, bool prepare, bool claim, bool owner = false, bool sysadmin = false) =>
        new("user", place, prepare, claim, owner, sysadmin);

    [Fact]
    public void App_ExpectedSignature_HasNoProblems() =>
        Assert.Empty(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.App, Sig(true, false, true)));

    [Fact]
    public void Ops_ExpectedSignature_HasNoProblems() =>
        Assert.Empty(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.Ops, Sig(true, true, false)));

    [Fact]
    public void App_WithSettlementPermission_IsReported()
    {
        var problems = PrincipalSignatureEvaluator.Evaluate(DbPrincipal.App, Sig(true, true, true));

        Assert.Single(problems);
        Assert.Contains("usp_PrepareSettlement", problems[0]);
        Assert.Contains("denied", problems[0]);
    }

    [Fact]
    public void Ops_WithGuestClaimPermission_IsReported() =>
        Assert.Contains(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.Ops, Sig(true, true, true)),
            p => p.Contains("usp_ClaimGuestOrder"));

    [Fact]
    public void MissingPackage_AllZero_IsReportedForBoth()
    {
        Assert.Contains(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.App, Sig(false, false, false)),
            p => p.Contains("usp_PlaceOrder") && p.Contains("granted"));
        Assert.Contains(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.Ops, Sig(false, false, false)),
            p => p.Contains("usp_PrepareSettlement") && p.Contains("granted"));
    }

    [Theory]
    [InlineData(DbPrincipal.App)]
    [InlineData(DbPrincipal.Ops)]
    public void DbOwnerOrSysAdmin_FailsReadiness(DbPrincipal principal)
    {
        var expected = principal == DbPrincipal.App ? Sig(true, false, true, owner: true, sysadmin: true)
                                                    : Sig(true, true, false, owner: true, sysadmin: true);

        var problems = PrincipalSignatureEvaluator.Evaluate(principal, expected);

        Assert.Contains(problems, p => p.Contains("db_owner"));
        Assert.Contains(problems, p => p.Contains("sysadmin"));
    }

    [Fact]
    public void UnknownPrincipal_IsReported() =>
        Assert.Single(PrincipalSignatureEvaluator.Evaluate((DbPrincipal)9, Sig(true, true, true)));
}


