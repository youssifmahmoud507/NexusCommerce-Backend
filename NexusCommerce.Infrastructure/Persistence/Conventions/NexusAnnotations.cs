using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Persistence.Conventions;

/// <summary>Annotation helpers that mark which principal may write an entity (plan D.3 item 12).</summary>
public static class NexusAnnotations
{
    public const string WritableBy = "Nexus:WritableBy";
    public const string Access = "Nexus:Access";
    public const string ReadOnlyValue = "ReadOnly";

    /// <summary>The entity may be written by these principals. Stored as "App", "Ops" or "App,Ops".</summary>
    public static EntityTypeBuilder<TEntity> MarkWritable<TEntity>(this EntityTypeBuilder<TEntity> builder, params DbPrincipal[] principals)
        where TEntity : class
    {
        builder.HasAnnotation(WritableBy, string.Join(",", principals.Select(p => p.ToString())));
        return builder;
    }

    /// <summary>The entity is never written through EF (procedure-owned or SELECT-only).</summary>
    public static EntityTypeBuilder<TEntity> MarkReadOnly<TEntity>(this EntityTypeBuilder<TEntity> builder) where TEntity : class
    {
        builder.HasAnnotation(Access, ReadOnlyValue);
        return builder;
    }
}

