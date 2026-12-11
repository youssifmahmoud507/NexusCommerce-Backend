using Microsoft.Extensions.Logging;

namespace NexusCommerce.Infrastructure.Diagnostics;


/// <summary>Stable event ids and names for the log events named in plan section 12.</summary>
public static class LogEvents
{
    public static readonly EventId StartupOptionsValidated = new(1001, "Startup.OptionsValidated");
    public static readonly EventId HealthPrincipalSignatureFailed = new(2001, "Health.PrincipalSignatureFailed");
    public static readonly EventId ProcedureExecuted = new(3001, "Procedure.Executed");
    public static readonly EventId ProcedureFailed = new(3002, "Procedure.Failed");
    public static readonly EventId ProcedureRetry = new(3003, "Procedure.Retry");
    public static readonly EventId RequestCompleted = new(4001, "Request.Completed");
}
