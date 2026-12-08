using System;
using System.Collections.Generic;
using System.Text;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Identity
{
    internal interface ICurrentUser
    {
        bool IsAuthenticated { get; }

        Guid? UserId { get; }

        IReadOnlyCollection<string> Roles { get; }

        bool IsInRole(string role);

        /// <summary>The user id, or an Unauthorized failure when there is none. Replaces the plan's throwing RequireUserId.</summary>
        Result<Guid> GetUserId();
    }


}
