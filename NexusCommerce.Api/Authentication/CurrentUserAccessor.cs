using NexusCommerce.Application.Abstractions.Identity;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Authentication;

/// <summary>
/// ICurrentUser from the HTTP context. Claim sub (or NameIdentifier) must be a canonical Guid;
/// otherwise the request is treated as unauthenticated. Anything else (IsActive...) is Module 2.
/// </summary>
public sealed class CurrentUserAccessor : ICurrentUser
{
    private readonly IHttpContextAccessor _accessor;

    public CurrentUserAccessor(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    public bool IsAuthenticated => UserClaims.TryGetUserId(_accessor.HttpContext?.User, out _);

    public Guid? UserId => UserClaims.TryGetUserId(_accessor.HttpContext?.User, out var id) ? id : null;

    public IReadOnlyCollection<string> Roles =>
        IsAuthenticated ? UserClaims.GetRoles(_accessor.HttpContext!.User) : Array.Empty<string>();

    public bool IsInRole(string role) => Roles.Contains(role, StringComparer.Ordinal);

    public Result<Guid> GetUserId() =>
        UserId is { } id
            ? Result.Success(id)
            : Result.Failure<Guid>(Error.Unauthorized("Common.Unauthorized", "Authentication is required."));
}


