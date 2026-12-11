using Microsoft.Extensions.Logging;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence;
using NexusCommerce.Infrastructure.Procedures;
using static NexusCommerce.UnitTests.Infrastructure.ProcedureTestSupport;

namespace NexusCommerce.UnitTests.Infrastructure;

/// <summary>SEC-M01-004: SQL Server error text can embed data values, so it must never reach the logs.</summary>
[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class SqlMessageLoggingTests
{
    private const string Sentinel = "SENTINEL-jane.doe@example.com";

    private static readonly SqlFault FaultWithData = new(
        2601, 14, 1,
        $"Cannot insert duplicate key row in object 'dbo.User' with unique index 'UX_User_Email'. The duplicate key value is ({Sentinel}).",
        "dbo.usp_Test", 7);

    private static readonly SqlErrorTranslator Translator = new(new SqlErrorCatalog(Array.Empty<ISqlErrorMap>()));

    [Fact]
    public void SaveChangesFault_IsLogged_WithoutTheSqlMessageText()
    {
        var logger = new ListLogger<SqlErrorTranslator>();

        var result = EfSaveChanges.FromFault(FaultWithData, Translator, logger);

        Assert.True(result.IsFailure);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.DoesNotContain(Sentinel, entry.Message);
        Assert.DoesNotContain("duplicate key", entry.Message);
        Assert.Contains("SqlNumber=2601", entry.Message);   // the number and location are still logged
        Assert.Contains("SqlProcedure=dbo.usp_Test", entry.Message);
    }

    [Fact]
    public void SaveChangesFault_PublicError_DoesNotContainTheSqlMessageText()
    {
        var result = EfSaveChanges.FromFault(FaultWithData, Translator, new ListLogger<SqlErrorTranslator>());

        Assert.DoesNotContain(Sentinel, result.Error.Message);
    }

    [Fact]
    public void ProcedureFailure_IsLogged_WithoutTheSqlMessageText()
    {
        var logger = new ListLogger<ProcedureExecutor>();
        var executor = new ProcedureExecutor(
            new CountingFactory(),
            Translator,
            Policy(new FakeDelay()),
            Microsoft.Extensions.Options.Options.Create(new DatabaseOptions()),
            logger);
        var failed = new ProcedureRunOutcome(
            Result.Failure<ProcedureResult>(DatabaseErrors.Unexpected), 1, FaultWithData);

        executor.LogOutcome(Call(), failed, TimeSpan.FromMilliseconds(5));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal("Procedure.Failed", entry.Event.Name);
        Assert.DoesNotContain(Sentinel, entry.Message);
        Assert.DoesNotContain("duplicate key", entry.Message);
        Assert.Contains("SqlNumber=2601", entry.Message);
    }
}
