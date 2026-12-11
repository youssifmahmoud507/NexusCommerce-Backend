using Microsoft.Data.SqlClient;

namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>A transaction on a caller-owned connection, used to hold locks while another call runs.</summary>
public sealed class HeldTransaction : IAsyncDisposable
{
    private HeldTransaction(SqlConnection connection, SqlTransaction transaction)
    {
        Connection = connection;
        Transaction = transaction;
    }

    public SqlConnection Connection { get; }

    public SqlTransaction Transaction { get; }

    public static async Task<HeldTransaction> OpenAsync(string connectionString)
    {
        var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        return new HeldTransaction(connection, (SqlTransaction)await connection.BeginTransactionAsync());
    }

    public async ValueTask DisposeAsync()
    {
        await Transaction.RollbackAsync();
        await Transaction.DisposeAsync();
        await Connection.DisposeAsync();
    }
}

