using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence.Interceptors;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class EntityAccessGuardTests
{
    // U-21 (no-throw version): a verdict instead of an exception
    [Fact]
    public void Added_WithoutWritableBy_IsBlocked()
    {
        var verdict = EntityAccessGuard.Check(DbPrincipal.App,
            new[] { new TrackedChange("Order", EntityState.Added, null) });

        Assert.False(verdict.IsAllowed);
        Assert.Equal(new[] { "Order" }, verdict.Offenders);
    }

    [Fact]
    public void WritableByOps_InAppContext_IsBlocked()
    {
        var verdict = EntityAccessGuard.Check(DbPrincipal.App,
            new[] { new TrackedChange("ShippingRate", EntityState.Modified, "Ops") });

        Assert.False(verdict.IsAllowed);
    }

    [Fact]
    public void WritableByApp_InAppContext_IsAllowed()
    {
        var verdict = EntityAccessGuard.Check(DbPrincipal.App,
            new[] { new TrackedChange("Cart", EntityState.Added, "App") });

        Assert.True(verdict.IsAllowed);
        Assert.Empty(verdict.Offenders);
    }

    [Fact]
    public void WritableByBoth_IsAllowedForEitherPrincipal()
    {
        var change = new[] { new TrackedChange("FinancialAdjustmentRequest", EntityState.Added, "App,Ops") };

        Assert.True(EntityAccessGuard.Check(DbPrincipal.App, change).IsAllowed);
        Assert.True(EntityAccessGuard.Check(DbPrincipal.Ops, change).IsAllowed);
    }

    [Theory]
    [InlineData(EntityState.Unchanged)]
    [InlineData(EntityState.Detached)]
    public void UnchangedOrDetached_IsIgnored(EntityState state)
    {
        var verdict = EntityAccessGuard.Check(DbPrincipal.App,
            new[] { new TrackedChange("Order", state, null) });

        Assert.True(verdict.IsAllowed);
    }

    [Fact]
    public void Deleted_WithoutWritableBy_IsBlocked()
    {
        var verdict = EntityAccessGuard.Check(DbPrincipal.Ops,
            new[] { new TrackedChange("AuditLog", EntityState.Deleted, null) });

        Assert.False(verdict.IsAllowed);
    }

    [Fact]
    public void Offenders_AreDistinctAndSorted()
    {
        var verdict = EntityAccessGuard.Check(DbPrincipal.App, new[]
        {
            new TrackedChange("Zeta", EntityState.Added, null),
            new TrackedChange("Alpha", EntityState.Added, null),
            new TrackedChange("Zeta", EntityState.Modified, null),
            new TrackedChange("Cart", EntityState.Added, "App")
        });

        Assert.Equal(new[] { "Alpha", "Zeta" }, verdict.Offenders);
    }

    [Fact]
    public void NoChanges_IsAllowed() =>
        Assert.True(EntityAccessGuard.Check(DbPrincipal.App, Array.Empty<TrackedChange>()).IsAllowed);
}



