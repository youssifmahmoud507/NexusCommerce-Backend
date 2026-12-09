using Microsoft.Data.SqlClient;

namespace NexusCommerce.IntegrationTests.Infrastructure;

public static class ConcurrencyHelpers
{
    /// <summary>Polls sys.dm_exec_requests on the owner connection until the session is blocked, or the timeout passes.</summary>
    public static async Task<bool> WaitUntilBlockedAsync(SqlConnection ownerConnection, int spid, TimeSpan timeout)
    {
        var deadline = DateTime.UtcNow + timeout;

        while (DateTime.UtcNow < deadline)
        {
            await using var command = ownerConnection.CreateCommand();
            command.CommandText = "SELECT blocking_session_id FROM sys.dm_exec_requests WHERE session_id = @spid";
            command.Parameters.AddWithValue("@spid", spid);

            var value = await command.ExecuteScalarAsync();
            if (value is int blocking && blocking != 0) return true;

            await Task.Delay(50);
        }

        return false;
    }
}

