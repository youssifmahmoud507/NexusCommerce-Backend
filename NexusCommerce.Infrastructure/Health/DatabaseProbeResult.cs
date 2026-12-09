using NexusCommerce.Application.Abstractions.Persistence;

namespace NexusCommerce.Infrastructure.Health;

/// <summary>Connected = the connection opened and the probe query ran. FailureReason is short and never contains secrets.</summary>
public sealed record DatabaseProbeResult(DbPrincipal Principal, bool Connected, PrincipalSignature? Signature, string? FailureReason);
