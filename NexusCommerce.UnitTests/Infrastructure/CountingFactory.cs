using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.UnitTests.Infrastructure;

internal sealed class CountingFactory : IDbConnectionFactory
{
    public int Calls { get; private set; }

    public Result<SqlConnection> Create(DbPrincipal principal)
    {
        Calls++;
        return Result.Failure<SqlConnection>(Error.Unexpected("Database.ConnectionStringInvalid", "test factory"));
    }
}



