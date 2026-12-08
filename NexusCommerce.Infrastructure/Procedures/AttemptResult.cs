using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>One try: its outcome and, when SQL Server raised an error, the fault.</summary>
public sealed record AttemptResult(Result<ProcedureResult> Outcome, SqlFault? Fault);
