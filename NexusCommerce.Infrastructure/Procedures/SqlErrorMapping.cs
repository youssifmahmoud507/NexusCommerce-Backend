using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// A module's explicit meaning for one SQL error number. Evidence names the SQL file and object
/// and the docs/Error_Code_Registry.md entry. Business meaning is never inferred from a number range.
/// </summary>
public sealed record SqlErrorMapping(int Number, string Code, ErrorType Type, string PublicMessage, string Evidence);
