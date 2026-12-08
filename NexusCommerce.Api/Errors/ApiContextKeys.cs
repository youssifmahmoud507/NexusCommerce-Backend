namespace NexusCommerce.Api.Errors;

/// <summary>Names shared by the error handling and the correlation middleware (S-10).</summary>
public static class ApiContextKeys
{
    public const string CorrelationIdItem = "Nexus.CorrelationId";
    public const string CorrelationIdHeader = "X-Correlation-Id";
    public const string IdempotentReplayedHeader = "Idempotent-Replayed";
    public const string CancelledCode = "Common.Cancelled";
}

