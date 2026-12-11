using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// The fixed public errors for technical database failures. Messages are generic on purpose:
/// no SQL number, SQL text, procedure name or parameter ever reaches a client.
/// </summary>
public static class DatabaseErrors
{
    private const string TryLater = "The service is temporarily unavailable. Please try again.";

    public static readonly Error PermissionDenied = new("Database.PermissionDenied", "The operation could not be completed.", ErrorType.Unexpected);

    public static readonly Error Timeout = new("Database.Timeout", TryLater, ErrorType.Unavailable);

    public static readonly Error Unavailable = new("Database.Unavailable", TryLater, ErrorType.Unavailable);

    public static readonly Error DeadlockVictim = new("Database.DeadlockVictim", TryLater, ErrorType.Unavailable);

    public static readonly Error DeadlockExhausted = new("Database.DeadlockExhausted", TryLater, ErrorType.Unavailable);

    /// <summary>The caller canceled (for example the request was aborted). S-09 treats it as a client abort, not a server error.</summary>
    public static readonly Error Cancelled = new("Common.Cancelled", "The request was canceled.", ErrorType.Unavailable);

    public static readonly Error Unexpected = new("Common.Unexpected", "An unexpected error occurred.", ErrorType.Unexpected);

    public static readonly Error ConcurrencyConflict = new("Common.ConcurrencyConflict", "The resource was changed by another request. Please reload and try again.", ErrorType.Conflict);
}
