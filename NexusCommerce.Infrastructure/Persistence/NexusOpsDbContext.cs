using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>Context for the nexus_ops principal (connection ConnectionStrings:NexusOps).</summary>
public sealed class NexusOpsDbContext(DbContextOptions<NexusOpsDbContext> options) : NexusDbContextBase(options, DbPrincipal.Ops)
{
}
