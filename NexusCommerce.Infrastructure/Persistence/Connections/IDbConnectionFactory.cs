using Microsoft.Data.SqlClient;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Persistence.Connections;

public interface IDbConnectionFactory
{
    /// <summary>
    /// A new, unopened connection for the principal. The caller opens it and must dispose it;
    /// a connection is never shared or stored.
    /// </summary>
    Result<SqlConnection> Create(DbPrincipal principal);
}
