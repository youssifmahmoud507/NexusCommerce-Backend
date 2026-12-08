namespace NexusCommerce.Domain.SharedKernel;

/// <summary>
/// All instants are UTC and truncated (floored) to milliseconds, never rounded up,
/// so a value never exceeds the SQL datetime2(3) clock (PD-02).
/// </summary>
public static class UtcTime
{
    public static bool IsUtc(DateTime value) => value.Kind == DateTimeKind.Utc;

    /// <exception cref="ArgumentException">The value's Kind is not Utc.</exception>
    public static DateTime Normalize(DateTime value)
    {
        if (!IsUtc(value))
            throw new ArgumentException(
                $"A UTC DateTime is required but Kind was {value.Kind}.", nameof(value));

        var floored = value.Ticks - (value.Ticks % TimeSpan.TicksPerMillisecond);
        return new DateTime(floored, DateTimeKind.Utc);
    }
}
