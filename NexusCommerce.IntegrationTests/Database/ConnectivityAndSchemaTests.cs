using System;
using System.Collections.Generic;
using System.Text;
using System.Transactions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.Infrastructure.Persistence;
using NexusCommerce.Infrastructure.Persistence.Conventions;
using NexusCommerce.Infrastructure.Procedures;
using NexusCommerce.IntegrationTests.Api.Unit;
using NexusCommerce.IntegrationTests.Infrastructure;

namespace NexusCommerce.IntegrationTests.Database;

[Trait("Layer", "Database")]
[Trait("Module", "Foundation")]
public class ConnectivityAndSchemaTests
{
    private static async Task<T?> Scalar<T>(SqlConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        var value = await command.ExecuteScalarAsync();
        return value is null or DBNull ? default : (T)value;
    }

    // DB-01
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db01_AppAndOps_ConnectAsDifferentUsers(RcsiMode mode)
    {
        var db = DatabaseHarness.Create(mode);
        await using var app = await db.OpenAsync(DbPrincipal.App);
        await using var ops = await db.OpenAsync(DbPrincipal.Ops);

        var appUser = await Scalar<string>(app, "SELECT USER_NAME()");
        var opsUser = await Scalar<string>(ops, "SELECT USER_NAME()");

        Assert.False(string.IsNullOrEmpty(appUser));
        Assert.False(string.IsNullOrEmpty(opsUser));
        Assert.NotEqual(appUser, opsUser);
    }

    // DB-02 and DB-03 (the signature check on the real database)
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db02_Db03_BothPrincipals_MatchTheirExpectedSignature(RcsiMode mode)
    {
        var probe = DatabaseHarness.Create(mode).CreateProbe();

        var app = await probe.ProbeAsync(DbPrincipal.App, CancellationToken.None);
        var ops = await probe.ProbeAsync(DbPrincipal.Ops, CancellationToken.None);

        Assert.True(app.Connected, app.FailureReason);
        Assert.True(ops.Connected, ops.FailureReason);

        Assert.True(app.Signature!.CanExecutePlaceOrder);
        Assert.False(app.Signature.CanExecutePrepareSettlement);
        Assert.True(app.Signature.CanExecuteClaimGuestOrder);
        Assert.True(ops.Signature!.CanExecutePlaceOrder);
        Assert.True(ops.Signature.CanExecutePrepareSettlement);
        Assert.False(ops.Signature.CanExecuteClaimGuestOrder);

        Assert.False(app.Signature.IsDbOwnerMember);
        Assert.False(app.Signature.IsSysAdmin);
        Assert.False(ops.Signature.IsDbOwnerMember);
        Assert.False(ops.Signature.IsSysAdmin);

        Assert.Empty(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.App, app.Signature));
        Assert.Empty(PrincipalSignatureEvaluator.Evaluate(DbPrincipal.Ops, ops.Signature));
    }

    // DB-04
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db04_TheDatabaseHasTheFixturesRcsiMode(RcsiMode mode)
    {
        await using var owner = await DatabaseHarness.Create(mode).OpenOwnerAsync();

        var on = await Scalar<bool>(owner,
            "SELECT is_read_committed_snapshot_on FROM sys.databases WHERE name = DB_NAME()");

        Assert.Equal(mode == RcsiMode.On, on);
    }

    // DB-10
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db10_TriggerCatalog_EqualsTheTriggersInTheDatabase(RcsiMode mode)
    {
        await using var owner = await DatabaseHarness.Create(mode).OpenOwnerAsync();
        await using var command = owner.CreateCommand();
        command.CommandText = """
            SELECT t.name, tr.name
            FROM sys.triggers tr
            JOIN sys.tables t ON tr.parent_id = t.object_id
            WHERE tr.is_ms_shipped = 0 AND tr.parent_class = 1;
            """;

        var actual = new HashSet<(string, string)>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                actual.Add((reader.GetString(0).ToLowerInvariant(), reader.GetString(1).ToLowerInvariant()));
            }
        }

        var catalog = TriggerCatalog.Entries
            .Select(e => (e.Table.ToLowerInvariant(), e.Trigger.ToLowerInvariant()))
            .ToHashSet();

        Assert.Equal(40, actual.Count);
        Assert.True(catalog.SetEquals(actual),
            "TriggerCatalog differs from sys.triggers. Missing in catalog: " +
            string.Join(", ", actual.Except(catalog)) + ". Not in database: " + string.Join(", ", catalog.Except(actual)));
    }

    // DB-11
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db11_TheAppContext_CanConnect_AndModelsNoEntityYet(RcsiMode mode)
    {
        var db = DatabaseHarness.Create(mode);
        Assert.True(db.Normalizer.GetEffectiveConnectionString(DbPrincipal.App).TryGetValue(out var connectionString));
        var options = new DbContextOptionsBuilder<NexusAppDbContext>().UseSqlServer(connectionString).Options;

        await using var context = new NexusAppDbContext(options);

        Assert.True(await context.Database.CanConnectAsync());
        Assert.Empty(context.Model.GetEntityTypes());
    }

    // DB-13 (hardening)
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db13_PackageInventory_MatchesTheSnapshot(RcsiMode mode)
    {
        await using var owner = await DatabaseHarness.Create(mode).OpenOwnerAsync();
        await using var command = owner.CreateCommand();
        command.CommandText = """
            SELECT
              (SELECT COUNT(*) FROM sys.procedures WHERE SCHEMA_NAME(schema_id) = 'dbo' AND name LIKE 'usp[_]%'),
              (SELECT COUNT(*) FROM sys.tables     WHERE SCHEMA_NAME(schema_id) = 'dbo'),
              (SELECT COUNT(*) FROM sys.triggers   WHERE is_ms_shipped = 0 AND parent_class = 1),
              (SELECT COUNT(*) FROM sys.views      WHERE SCHEMA_NAME(schema_id) = 'dbo');
            """;

        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());

        Assert.Equal(61, reader.GetInt32(0));
        Assert.Equal(59, reader.GetInt32(1));
        Assert.Equal(40, reader.GetInt32(2));
        Assert.Equal(13, reader.GetInt32(3));
    }

    // DB-14 (hardening, PD-08)
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db14_RuntimePrincipals_CannotSelectTheGuestHash(RcsiMode mode)
    {
        var db = DatabaseHarness.Create(mode);

        foreach (var principal in new[] { DbPrincipal.App, DbPrincipal.Ops })
        {
            await using var connection = await db.OpenAsync(principal);
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT TOP (1) GuestAccessTokenHash FROM dbo.[Order];";

            var exception = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteScalarAsync());

            Assert.Equal(230, exception.Number);
        }
    }
}


[Trait("Layer", "Database")]
[Trait("Module", "Foundation")]
public class ProcedureExecutorDatabaseTests
{
    private static ProcedureCall Cleanup(int batch, bool retryable = false) => new()
    {
        Name = "dbo.usp_CleanupIdempotencyBatch",
        Principal = DbPrincipal.App,
        Parameters = new[]
        {
            SqlParam.Int("Batch", batch),
            SqlParam.OutputInt("Deleted"),
            SqlParam.OutputInt("StaleInProgress")
        },
        Retryable = retryable,
        RetryJustification = retryable
            ? "TEST ONLY: harmless existing procedure that deletes only completed expired idempotency rows; one transaction; repeat is safe."
            : null
    };

    private static ProcedureCall ListExceptions(DbPrincipal principal, byte kind) => new()
    {
        Name = "dbo.usp_ListFulfillmentExceptions",
        Principal = principal,
        Parameters = new[]
        {
            SqlParam.TinyInt("Kind", kind),
            SqlParam.Int("OlderThanMinutes", 0),
            SqlParam.Int("Batch", 10),
            SqlParam.Guid("SellerId", Guid.NewGuid())
        },
        ReadResultSet = async (reader, ct) =>
        {
            var rows = 0;
            while (await reader.ReadAsync(ct)) rows++;
            return rows;
        }
    };

    // DB-05
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db05_Cleanup_ReturnsTypedOutputs(RcsiMode mode)
    {
        var executor = DatabaseHarness.Create(mode).CreateExecutor(new CapturingLogger<ProcedureExecutor>());

        var result = await executor.ExecuteAsync(Cleanup(10), CancellationToken.None);

        Assert.True(result.TryGetValue(out var procedure), result.Error.Code);
        Assert.True(procedure.TryGetOutput<int>("Deleted", out var deleted));
        Assert.True(procedure.TryGetOutput<int>("StaleInProgress", out var stale));
        Assert.True(deleted >= 0);
        Assert.True(stale >= 0);
    }

    // DB-06
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db06_BatchZero_IsAnUnmappedThrow_SoItIsUnexpected_WithTheNumberOnlyInTheLog(RcsiMode mode)
    {
        var logger = new CapturingLogger<ProcedureExecutor>();
        var executor = DatabaseHarness.Create(mode).CreateExecutor(logger);

        var result = await executor.ExecuteAsync(Cleanup(0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Common.Unexpected", result.Error.Code);
        Assert.DoesNotContain("51130", result.Error.Message);
        Assert.Contains(logger.Entries, e => e.State.Contains("SqlNumber=51130") && e.Message.Contains("in 1 attempt(s)"));
    }

    // DB-07
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db07_ListExceptions_AsOps_ReturnsAnEmptyResultSet(RcsiMode mode)
    {
        var executor = DatabaseHarness.Create(mode).CreateExecutor(new CapturingLogger<ProcedureExecutor>());

        var result = await executor.ExecuteAsync(ListExceptions(DbPrincipal.Ops, 0), CancellationToken.None);

        Assert.True(result.TryGetValue(out var procedure), result.Error.Code);
        Assert.True(procedure.TryGetRows<int>(out var rows));
        Assert.Equal(0, rows);
    }

    // DB-08
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db08_ListExceptions_AsApp_IsPermissionDenied(RcsiMode mode)
    {
        var logger = new CapturingLogger<ProcedureExecutor>();
        var executor = DatabaseHarness.Create(mode).CreateExecutor(logger);

        var result = await executor.ExecuteAsync(ListExceptions(DbPrincipal.App, 0), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal("Database.PermissionDenied", result.Error.Code);
        Assert.Contains(logger.Entries, e => e.State.Contains("SqlNumber=229") && e.Message.Contains("in 1 attempt(s)"));
    }

    // DB-09
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db09_InvalidKind_IsUnexpectedWithoutAMap_AndMappedWithATestMap(RcsiMode mode)
    {
        var db = DatabaseHarness.Create(mode);
        var withoutMap = await db.CreateExecutor(new CapturingLogger<ProcedureExecutor>())
            .ExecuteAsync(ListExceptions(DbPrincipal.Ops, 9), CancellationToken.None);
        var withMap = await db.CreateExecutor(new CapturingLogger<ProcedureExecutor>(), new TestInvalidKindMap())
            .ExecuteAsync(ListExceptions(DbPrincipal.Ops, 9), CancellationToken.None);

        Assert.Equal("Common.Unexpected", withoutMap.Error.Code);
        Assert.Equal(ErrorType.Unexpected, withoutMap.Error.Type);
        Assert.Equal("Test.InvalidKind", withMap.Error.Code);
        Assert.Equal(ErrorType.BusinessRule, withMap.Error.Type);
        Assert.DoesNotContain("52214", withoutMap.Error.Message + withMap.Error.Message);
    }

    // DB-12 (hardening)
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db12_RetryPath_InjectedDeadlock_ThenARealCall_SucceedsOnTheSecondAttempt(RcsiMode mode)
    {
        var db = DatabaseHarness.Create(mode);
        var executor = db.CreateExecutor(new CapturingLogger<ProcedureExecutor>());
        var policy = new RetryPolicy(new NoDelay(), db.Options);
        var call = Cleanup(10, retryable: true);
        var seen = new List<ProcedureCall>();
        var first = true;

        var run = await policy.RunAsync(call, async ct =>
        {
            seen.Add(call);
            if (first)
            {
                first = false;
                return new AttemptResult(
                    Result.Failure<ProcedureResult>(DatabaseErrors.DeadlockVictim),
                    new SqlFault(1205, 13, 51, "injected deadlock", null, 0));
            }

            return await executor.ExecuteOnceAsync(call, ct);
        }, CancellationToken.None);

        Assert.True(run.Outcome.IsSuccess);
        Assert.Equal(2, run.Attempts);
        Assert.All(seen, c => Assert.Same(call, c));
    }

    // DB-15
    [RequiresDatabaseTheory, RcsiModes]
    public async Task Db15_ConnectionsDoNotEnlistInAnAmbientTransaction(RcsiMode mode)
    {
        var db = DatabaseHarness.Create(mode);

        using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
        await using var connection = await db.OpenAsync(DbPrincipal.App);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT @@TRANCOUNT";

        var count = (int)(await command.ExecuteScalarAsync())!;

        Assert.Equal(0, count);
        // the scope is disposed without Complete()
    }
}

