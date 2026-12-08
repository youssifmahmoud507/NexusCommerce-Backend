using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace NexusCommerce.Infrastructure.Persistence.Conventions;

/// <summary>
/// UTC datetime2(3) converter. It never throws:
/// to the database, Local becomes UTC, Unspecified is treated as UTC, and the value is floored
/// (never rounded up) to milliseconds; from the database, the Kind is set to Utc.
/// Callers should still validate with UtcTime.IsUtc at the boundary.
/// </summary>
public sealed class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
{
    public UtcDateTimeConverter() : base(value => ToProvider(value), value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
    {
    }

    public static DateTime ToProvider(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
        var floored = utc.Ticks - (utc.Ticks % TimeSpan.TicksPerMillisecond);
        return new DateTime(floored, DateTimeKind.Utc);
    }
}

