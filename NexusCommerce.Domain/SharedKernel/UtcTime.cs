namespace NexusCommerce.Domain.SharedKernel;

/// <summary>
/// All instants are UTC and floored (never rounded up) to milliseconds, so a value never
/// exceeds the SQL datetime2(3) clock (PD-02).
/// </summary>
public static class UtcTime
{
    public static bool IsUtc(DateTime value) => value.Kind == DateTimeKind.Utc;

    /// <summary>Failure (Common.ValidationFailed) when the Kind is not Utc.</summary>
    public static Result<DateTime> Normalize(DateTime value)
    {
        if (!IsUtc(value))
        {
            return Result.Failure<DateTime>(Error.Validation("Common.ValidationFailed", "A UTC timestamp is required."));
        }

        var floored = value.Ticks - (value.Ticks % TimeSpan.TicksPerMillisecond);
        return Result.Success(new DateTime(floored, DateTimeKind.Utc));
    }
}
