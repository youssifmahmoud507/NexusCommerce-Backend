using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Application.Abstractions.Ids;

namespace NexusCommerce.Infrastructure.Ids;
/// <summary>
/// RFC 9562 UUIDv7 via Guid.CreateVersion7 with the supplied clock. Ordering is guaranteed only across
/// different milliseconds. The clock is always supplied by dependency injection; a null clock (a wiring
/// mistake) fails loudly on first use instead of silently using the system clock (review F-02).
/// </summary>
public sealed class UuidV7IdGenerator(TimeProvider timeProvider) : IIdGenerator
{
    private readonly TimeProvider _timeProvider = timeProvider;

    public Guid NewId() => Guid.CreateVersion7(_timeProvider.GetUtcNow());
}
