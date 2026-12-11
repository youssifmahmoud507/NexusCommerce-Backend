using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Health;

/// <summary>
/// Compares the observed signature with the expected one: App = PlaceOrder yes, PrepareSettlement no,
/// ClaimGuestOrder yes. Ops = yes, yes, no. Neither may be db_owner or sysadmin (a connection running as
/// dbo/sysadmin must make readiness fail, R-10). [PROPOSAL: verified by the owner's first run.]
/// </summary>
public static class PrincipalSignatureEvaluator
{
    public static IReadOnlyList<string> Evaluate(DbPrincipal principal, PrincipalSignature signature)
    {
        var problems = new List<string>();

        bool placeOrder, prepareSettlement, claimGuestOrder;
        if (principal == DbPrincipal.App)
        {
            (placeOrder, prepareSettlement, claimGuestOrder) = (true, false, true);
        }
        else if (principal == DbPrincipal.Ops)
        {
            (placeOrder, prepareSettlement, claimGuestOrder) = (true, true, false);
        }
        else
        {
            problems.Add("Unknown database principal.");
            return problems;
        }

        Check(problems, principal, "dbo.usp_PlaceOrder", placeOrder, signature.CanExecutePlaceOrder);
        Check(problems, principal, "dbo.usp_PrepareSettlement", prepareSettlement, signature.CanExecutePrepareSettlement);
        Check(problems, principal, "dbo.usp_ClaimGuestOrder", claimGuestOrder, signature.CanExecuteClaimGuestOrder);

        if (signature.IsDbOwnerMember) problems.Add($"{principal}: the login must not be a db_owner member.");
        if (signature.IsSysAdmin) problems.Add($"{principal}: the login must not be a sysadmin.");

        return problems;
    }

    private static void Check(List<string> problems, DbPrincipal principal, string procedure, bool expected, bool actual)
    {
        if (expected != actual)
        {
            problems.Add($"{principal}: EXECUTE on {procedure} should be {(expected ? "granted" : "denied")}.");
        }
    }
}
