using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace NexusCommerce.Infrastructure.Persistence.Conventions;

/// <summary>
/// Disables the SQL OUTPUT clause for every entity mapped to a table that has a trigger
/// (SQL Server does not allow OUTPUT on such tables). Modules configure nothing per entity.
/// Applied as a model post-pass in NexusDbContextBase. NOT verified at runtime until the first
/// trigger-table write (Module 3).
/// </summary>
public static class TriggerTablesConvention
{
    public static void Apply(IMutableEntityType entityType)
    {
        var table = entityType.GetTableName();

        if (table is not null && TriggerCatalog.ContainsTable(table))
        {
            entityType.UseSqlOutputClause(false);
        }
    }
}

