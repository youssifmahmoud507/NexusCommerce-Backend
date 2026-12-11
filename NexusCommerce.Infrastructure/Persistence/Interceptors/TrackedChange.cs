using Microsoft.EntityFrameworkCore;

namespace NexusCommerce.Infrastructure.Persistence.Interceptors;

public readonly record struct TrackedChange(string EntityTypeName, EntityState State, string? WritableBy);

