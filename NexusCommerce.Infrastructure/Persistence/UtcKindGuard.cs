using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>
/// F-02 control. The UTC value converter cannot reject a bad value without throwing, so the unit of work
/// checks first: any Added or (really) Modified DateTime whose Kind is not Utc blocks the save with a failure.
/// A module must normalize with UtcTime.Normalize before it saves.
/// </summary>
public static class UtcKindGuard
{
    /// <returns>"Entity.Property" for every offending value (empty when all values are UTC).</returns>
    public static IReadOnlyList<string> Check(ChangeTracker tracker)
    {
        var offenders = new SortedSet<string>(StringComparer.Ordinal);

        foreach (var entry in tracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified))
            {
                continue;
            }

            foreach (var property in entry.Properties)
            {
                if (entry.State == EntityState.Modified && !property.IsModified)
                {
                    continue;
                }

                if (property.CurrentValue is DateTime value && !UtcTime.IsUtc(value))
                {
                    offenders.Add($"{entry.Metadata.ClrType.Name}.{property.Metadata.Name}");
                }
            }
        }

        return offenders.ToArray();
    }
}
