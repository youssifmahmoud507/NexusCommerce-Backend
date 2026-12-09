namespace NexusCommerce.Api.Middleware;

/// <summary>Accepts only ^[A-Za-z0-9_-]{8,64}$ (AuditLog.CorrelationId is varchar(64)). Stops log/audit injection.</summary>
public static class CorrelationIdValidator
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    public static bool IsValid(string? value)
    {
        if (value is null || value.Length < MinLength || value.Length > MaxLength)
        {
            return false;
        }

        foreach (var c in value)
        {
            var allowed = (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') ||
                          (c >= '0' && c <= '9') || c == '_' || c == '-';
            if (!allowed) return false;
        }

        return true;
    }
}

