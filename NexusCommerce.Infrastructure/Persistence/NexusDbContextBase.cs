using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Persistence.Conventions;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>
/// Shared base of both contexts. No DbSet properties of business entities live here;
/// modules add IEntityTypeConfiguration classes that are discovered automatically.
/// Both contexts have the same model; the principal only decides which entities may be written.
/// </summary>
public abstract class NexusDbContextBase(DbContextOptions options, DbPrincipal principal) : DbContext(options)
{
    private readonly List<string> _blockedSaves = [];

    public DbPrincipal Principal { get; } = principal;

    /// <summary>Called by WritableEntityInterceptor when it suppressed a save (F-02: a blocked save must be detectable).</summary>
    internal void RecordBlockedSave(IEnumerable<string> entityTypes) => _blockedSaves.AddRange(entityTypes);

    /// <summary>The entity types of saves blocked since the last call (empty when none). Clears the record.</summary>
    public IReadOnlyList<string> TakeBlockedSave()
    {
        var blocked = _blockedSaves.Distinct().ToArray();
        _blockedSaves.Clear();
        return blocked;
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NexusDbContextBase).Assembly);

        // Must run after every module configuration.
        NexusModelConventions.Apply(modelBuilder.Model);
    }
}


