using Microsoft.Extensions.Logging.Abstractions;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

internal static class ProcedureTestSupport
{
    public static ProcedureCall Call(bool retryable = false, string? justification = null) => new()
    {
        Name = "dbo.usp_Test",
        Principal = DbPrincipal.App,
        Retryable = retryable,
        RetryJustification = justification
    };

    public static RetryPolicy Policy(FakeDelay delay, int maxAttempts = 5) =>
        new(delay, Microsoft.Extensions.Options.Options.Create(new DatabaseOptions { RetryMaxAttempts = maxAttempts }));

    public static ProcedureExecutor Executor(IDbConnectionFactory factory, FakeDelay? delay = null)
    {
        var fake = delay ?? new FakeDelay();
        return new ProcedureExecutor(factory, new SqlErrorTranslator(new SqlErrorCatalog(Array.Empty<ISqlErrorMap>())), Policy(fake), Microsoft.Extensions.Options.Options.Create(new DatabaseOptions()), NullLogger<ProcedureExecutor>.Instance);
    }

    public static AttemptResult Success() =>
        new(Result.Success(ProcedureResult.Empty), null);

    public static AttemptResult Failed(int sqlNumber, Error error) =>
        new(Result.Failure<ProcedureResult>(error), new SqlFault(sqlNumber, 16, 1, "test message", "dbo.usp_Test", 1));
}

