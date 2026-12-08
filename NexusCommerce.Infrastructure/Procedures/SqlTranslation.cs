using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>PublicError goes to the caller. Diagnostic goes to the structured log only.</summary>
public sealed record SqlTranslation(Error PublicError, SqlFault Diagnostic);
