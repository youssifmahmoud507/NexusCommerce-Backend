using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Application.Abstractions.Ids;

namespace NexusCommerce.Infrastructure.Ids
{
    /// <summary>
    /// RFC 9562 UUIDv7 via Guid.CreateVersion7 with the supplied clock.
    /// Ordering is guaranteed only across different milliseconds.
    /// A null clock falls back to TimeProvider.System instead of throwing.
    /// </summary>
    public sealed class UuidV7IdGenerator(TimeProvider timeProvider) : IIdGenerator
    {
        private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

        public Guid NewId() => Guid.CreateVersion7(_timeProvider.GetUtcNow());
    }


}
