using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using NexusCommerce.Api.Authentication;
using NexusCommerce.Application.Abstractions.Identity;

namespace NexusCommerce.IntegrationTests.Api.Unit;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class AuthenticationTests
{
    private static ClaimsPrincipal User(string? subject, params string[] roles)
    {
        var claims = new List<Claim>();
        if (subject is not null) claims.Add(new Claim("sub", subject));
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }

    private static CurrentUserAccessor Accessor(ClaimsPrincipal principal) =>
        new(new HttpContextAccessor { HttpContext = new DefaultHttpContext { User = principal } });

    // ---- policies (API-06 semantics)
    private static async Task<bool> Allowed(ClaimsPrincipal user, string policy)
    {
        using var provider = new ServiceCollection().AddLogging().AddAuthorization(AuthorizationPolicies.Register)
            .BuildServiceProvider();
        var result = await provider.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, null, policy);
        return result.Succeeded;
    }

    [Theory]
    [InlineData(PolicyNames.Admin, RoleNames.Admin, true)]
    [InlineData(PolicyNames.Admin, RoleNames.Support, false)]
    [InlineData(PolicyNames.Finance, RoleNames.Finance, true)]
    [InlineData(PolicyNames.Finance, RoleNames.Admin, false)]
    [InlineData(PolicyNames.Support, RoleNames.Support, true)]
    [InlineData(PolicyNames.Inspector, RoleNames.Inspector, true)]
    [InlineData(PolicyNames.Inspector, RoleNames.Admin, false)]
    [InlineData(PolicyNames.AdminOrSupport, RoleNames.Admin, true)]
    [InlineData(PolicyNames.AdminOrSupport, RoleNames.Support, true)]
    [InlineData(PolicyNames.AdminOrSupport, RoleNames.Finance, false)]
    [InlineData(PolicyNames.FinanceOrAdmin, RoleNames.Finance, true)]
    [InlineData(PolicyNames.FinanceOrAdmin, RoleNames.Admin, true)]
    [InlineData(PolicyNames.FinanceOrAdmin, RoleNames.Support, false)]
    public async Task RolePolicies_AllowOnlyTheirRoles(string policy, string role, bool expected) =>
        Assert.Equal(expected, await Allowed(User(Guid.NewGuid().ToString(), role), policy));

    [Fact]
    public async Task Authenticated_RequiresAnAuthenticatedUser()
    {
        Assert.True(await Allowed(User(Guid.NewGuid().ToString()), PolicyNames.Authenticated));
        Assert.False(await Allowed(new ClaimsPrincipal(new ClaimsIdentity()), PolicyNames.Authenticated));
    }

    [Theory]
    [InlineData(PolicyNames.Admin)]
    [InlineData(PolicyNames.Finance)]
    [InlineData(PolicyNames.AdminOrSupport)]
    public async Task Anonymous_IsDeniedEverywhere(string policy) =>
        Assert.False(await Allowed(new ClaimsPrincipal(new ClaimsIdentity()), policy));

    // ---- CurrentUserAccessor (API-18 semantics)
    [Fact]
    public void ValidSub_IsAuthenticated_WithRoles()
    {
        var id = Guid.NewGuid();
        var accessor = Accessor(User(id.ToString(), RoleNames.Admin, RoleNames.Finance));

        Assert.True(accessor.IsAuthenticated);
        Assert.Equal(id, accessor.UserId);
        Assert.True(accessor.IsInRole(RoleNames.Admin));
        Assert.False(accessor.IsInRole(RoleNames.Support));
        Assert.Equal(2, accessor.Roles.Count);
        Assert.True(accessor.GetUserId().TryGetValue(out var read));
        Assert.Equal(id, read);
    }

    [Theory]
    [InlineData("not-a-guid")]
    [InlineData("")]
    [InlineData("00000000-0000-0000-0000-000000000000")]
    [InlineData("{6f1d0c52-0000-4000-8000-000000000001}")]
    public void InvalidSub_IsTreatedAsUnauthenticated(string subject)
    {
        var accessor = Accessor(User(subject, RoleNames.Admin));

        Assert.False(accessor.IsAuthenticated);
        Assert.Null(accessor.UserId);
        Assert.Empty(accessor.Roles);
        Assert.False(accessor.IsInRole(RoleNames.Admin));
        Assert.Equal("Common.Unauthorized", accessor.GetUserId().Error.Code);
    }

    [Fact]
    public void NameIdentifierClaim_IsAccepted_WhenThereIsNoSub()
    {
        var id = Guid.NewGuid();
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim(ClaimTypes.NameIdentifier, id.ToString()) }, "test"));

        Assert.Equal(id, Accessor(principal).UserId);
    }

    [Fact]
    public void UnauthenticatedIdentity_WithValidSub_IsStillUnauthenticated()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            new[] { new Claim("sub", Guid.NewGuid().ToString()) }));

        Assert.False(Accessor(principal).IsAuthenticated);
    }

    [Fact]
    public void NoHttpContext_IsUnauthenticated()
    {
        var accessor = new CurrentUserAccessor(new HttpContextAccessor());

        Assert.False(accessor.IsAuthenticated);
        Assert.Null(accessor.UserId);
        Assert.Empty(accessor.Roles);
    }

    [Fact]
    public void RoleClaimNamedRole_IsAlsoRecognized()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim("sub", Guid.NewGuid().ToString()), new Claim("role", RoleNames.Support)
        }, "test"));

        Assert.True(Accessor(principal).IsInRole(RoleNames.Support));
    }

    // ---- UnconfiguredAuthenticationHandler (API-05 semantics)
    [Fact]
    public async Task UnconfiguredScheme_NeverAuthenticates_AndChallengesWith401()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAuthentication(UnconfiguredAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, UnconfiguredAuthenticationHandler>(
                UnconfiguredAuthenticationHandler.SchemeName, _ => { });
        using var provider = services.BuildServiceProvider();
        var context = new DefaultHttpContext { RequestServices = provider };

        var authenticate = await context.AuthenticateAsync(UnconfiguredAuthenticationHandler.SchemeName);
        await context.ChallengeAsync(UnconfiguredAuthenticationHandler.SchemeName);

        Assert.False(authenticate.Succeeded);
        Assert.True(authenticate.None);
        Assert.Equal(401, context.Response.StatusCode);
    }
}



