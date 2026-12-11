using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.Infrastructure.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;
using NexusCommerce.Infrastructure.Procedures;
using NexusCommerce.IntegrationTests.Api.Unit;

namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>Real connections, executor and probe for one configured database. No mocks.</summary>
internal sealed class DatabaseHarness
{
    private DatabaseHarness(DatabaseConnections connections)
    {
        Connections = connections;
        var options = new DatabaseOptions
        {
            AppConnectionString = connections.App,
            OpsConnectionString = connections.Ops,
            EnvironmentName = DatabaseOptions.TestingEnvironment
        };
        Options = Microsoft.Extensions.Options.Options.Create(options);
        Normalizer = new ConnectionStringNormalizer(Options);
        Factory = new DbConnectionFactory(Normalizer);
    }

    public DatabaseConnections Connections { get; }

    public IOptions<DatabaseOptions> Options { get; }

    public ConnectionStringNormalizer Normalizer { get; }

    public IDbConnectionFactory Factory { get; }

    public static DatabaseHarness Create(RcsiMode mode) => new(DatabaseEnvironment.For(mode));

    public ProcedureExecutor CreateExecutor(CapturingLogger<ProcedureExecutor> logger, params ISqlErrorMap[] maps) =>
        new(Factory,
            new SqlErrorTranslator(new SqlErrorCatalog(maps)),
            new RetryPolicy(new NoDelay(), Options),
            Options,
            logger);

    public DatabaseProbe CreateProbe() =>
        new(Factory, TimeProvider.System, NullLogger<DatabaseProbe>.Instance);

    public async Task<SqlConnection> OpenOwnerAsync()
    {
        var connection = new SqlConnection(Connections.Owner);
        await connection.OpenAsync();
        return connection;
    }

    public async Task<SqlConnection> OpenAsync(DbPrincipal principal)
    {
        var created = Factory.Create(principal);
        Assert.True(created.TryGetValue(out var connection), created.Error.Message);
        await connection.OpenAsync();
        return connection;
    }
}

