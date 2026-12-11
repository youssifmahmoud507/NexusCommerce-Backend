using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace NexusCommerce.Infrastructure.Persistence.Conventions;

/// <summary>
/// Model post-pass applied after every module configuration. Explicit module settings win:
/// a property with an explicit column type, precision or converter is left alone, and an
/// explicitly configured delete behavior is kept.
/// </summary>
public static class NexusModelConventions
{
    private static readonly UtcDateTimeConverter DateTimeConverter = new();

    public static void Apply(IMutableModel model)
    {
        foreach (var entityType in model.GetEntityTypes())
        {
            ApplyProperties(entityType);
            ApplyForeignKeys(entityType);
            TriggerTablesConvention.Apply(entityType);
        }
    }

    private static void ApplyProperties(IMutableEntityType entityType)
    {
        var primaryKey = entityType.FindPrimaryKey();

        foreach (var property in entityType.GetProperties())
        {
            var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
            var hasExplicitColumnType = property.FindAnnotation(RelationalAnnotationNames.ColumnType) is not null;

            if (clrType == typeof(DateTime))
            {
                if (!hasExplicitColumnType) property.SetColumnType("datetime2(3)");
                if (property.GetValueConverter() is null) property.SetValueConverter(DateTimeConverter);
            }
            else if (clrType == typeof(decimal))
            {
                if (!hasExplicitColumnType && property.GetPrecision() is null)
                {
                    property.SetPrecision(18);
                    property.SetScale(2);
                }
            }

            if (clrType == typeof(Guid) &&
                primaryKey is { Properties.Count: 1 } &&
                primaryKey.Properties[0] == property)
            {
                property.ValueGenerated = ValueGenerated.Never;
            }
        }
    }

    private static void ApplyForeignKeys(IMutableEntityType entityType)
    {
        foreach (var foreignKey in entityType.GetForeignKeys())
        {
            var source = (foreignKey as IConventionForeignKey)?.GetDeleteBehaviorConfigurationSource();

            if (source is null || source == ConfigurationSource.Convention)
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }
}

