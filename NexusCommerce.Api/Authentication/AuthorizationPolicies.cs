using Microsoft.AspNetCore.Authorization;
using NexusCommerce.Application.Abstractions.Identity;

namespace NexusCommerce.Api.Authentication;

/// <summary>
/// Role-claim policies (pure claims, no database). ActiveUser (D-04) and SellerOwner are
/// registered by Modules 2 and 3.
/// </summary>
public static class AuthorizationPolicies
{
    public static void Register(AuthorizationOptions options)
    {
        options.AddPolicy(PolicyNames.Authenticated, p => p.RequireAuthenticatedUser());
        options.AddPolicy(PolicyNames.Admin, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Admin));
        options.AddPolicy(PolicyNames.Finance, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Finance));
        options.AddPolicy(PolicyNames.Support, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Support));
        options.AddPolicy(PolicyNames.Inspector, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Inspector));
        options.AddPolicy(PolicyNames.AdminOrSupport, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Admin, RoleNames.Support));
        options.AddPolicy(PolicyNames.FinanceOrAdmin, p => p.RequireAuthenticatedUser().RequireRole(RoleNames.Finance, RoleNames.Admin));
    }
}


