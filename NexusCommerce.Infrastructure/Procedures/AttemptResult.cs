using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Diagnostics;
using NexusCommerce.Infrastructure.Options;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>One try: its outcome and, when SQL Server raised an error, the fault.</summary>
public sealed record AttemptResult(Result<ProcedureResult> Outcome, SqlFault? Fault);
