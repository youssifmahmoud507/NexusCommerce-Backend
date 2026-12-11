using Microsoft.Data.SqlClient;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Infrastructure.Persistence.Connections;

/// <summary>Singleton. Never opens a connection.</summary>
public sealed class DbConnectionFactory(ConnectionStringNormalizer normalizer) : IDbConnectionFactory
{
    private readonly ConnectionStringNormalizer _normalizer = normalizer;

    public Result<SqlConnection> Create(DbPrincipal principal)
    {
        var connectionString = _normalizer.GetEffectiveConnectionString(principal);

        return connectionString.TryGetValue(out var value)
            ? Result.Success(new SqlConnection(value))
            : Result.Failure<SqlConnection>(connectionString.Error);
    }
}
