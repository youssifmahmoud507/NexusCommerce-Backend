using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>Final outcome after all tries.</summary>
public sealed record ProcedureRunOutcome(Result<ProcedureResult> Outcome, int Attempts, SqlFault? LastFault);
