namespace NexusCommerce.Infrastructure.Health;

/// <summary>What the database says about the connected principal (plan E.9).</summary>
public sealed record PrincipalSignature(string UserName, bool CanExecutePlaceOrder, bool CanExecutePrepareSettlement, bool CanExecuteClaimGuestOrder, bool IsDbOwnerMember, bool IsSysAdmin);
