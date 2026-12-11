using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Persistence;

/// <summary>Context for the nexus_app principal (connection ConnectionStrings:NexusApp).</summary>
public sealed class NexusAppDbContext(DbContextOptions<NexusAppDbContext> options) : NexusDbContextBase(options, DbPrincipal.App)
{
}
