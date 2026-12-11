using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>Final outcome after all tries.</summary>
public sealed record ProcedureRunOutcome(Result<ProcedureResult> Outcome, int Attempts, SqlFault? LastFault);
