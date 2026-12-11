using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence.Conventions;

namespace NexusCommerce.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Defense in depth: blocks a save when a tracked Added/Modified/Deleted entity is not marked
/// writable for the context's principal (the database also denies the write).
/// The check is a pure function; it never throws.
/// </summary>
public static class EntityAccessGuard
{
    public static GuardVerdict Check(DbPrincipal principal, IEnumerable<TrackedChange> changes)
    {
        var principalName = principal.ToString();
        var offenders = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var change in changes)
        {
            if (change.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            var writers = change.WritableBy?.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            var allowed = writers is not null && writers.Contains(principalName, StringComparer.Ordinal);

            if (!allowed)
            {
                offenders.Add(change.EntityTypeName);
            }
        }

        return new GuardVerdict(offenders.ToArray());
    }

    public static GuardVerdict CheckTracker(ChangeTracker tracker, DbPrincipal principal) => Check(principal, tracker.Entries().Select(entry => new TrackedChange(entry.Metadata.ClrType.Name, entry.State, entry.Metadata.FindAnnotation(NexusAnnotations.WritableBy)?.Value as string)));
}

