using System.Data.Common;
using System.Reflection;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using NexusCommerce.Application.Abstractions.Persistence;
using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;
using static NexusCommerce.UnitTests.Infrastructure.ProcedureTestSupport;

namespace NexusCommerce.UnitTests.Infrastructure;

[Trait("Layer", "Unit")]
[Trait("Module", "Foundation")]
public class ProcedureCallAndGatewayTests
{
    private sealed class ProbeGateway : ProcedureGatewayBase
    {
        public ProbeGateway(ProcedureExecutor executor)
            : base(executor, NullLogger.Instance, "Probe")
        {
        }

        public Result<string> Map(byte outcome) => MapOutcome(outcome, new Dictionary<byte, Result<string>>
        {
            [0] = Result.Success("ok"),
            [1] = Result.Failure<string>(Error.NotFound("Probe.Missing", "Missing."))
        });

        public Task<Result<ProcedureResult>> Run(ProcedureCall call, CancellationToken ct) => ExecuteAsync(call, ct);
    }

    // U-30
    [Fact]
    public void ProcedureCall_Defaults_AreSafe()
    {
        var call = new ProcedureCall { Name = "dbo.usp_X", Principal = DbPrincipal.Ops };

        Assert.False(call.Retryable);
        Assert.Null(call.RetryJustification);
        Assert.Null(call.ReadResultSet);
        Assert.Null(call.CommandTimeoutSeconds);
        Assert.Empty(call.Parameters);
        Assert.Equal("dbo.usp_X", call.Name);
        Assert.Equal(DbPrincipal.Ops, call.Principal);
    }

    [Fact]
    public void ProcedureCall_HasNoConnectionOrTransactionMember() =>
        Assert.Empty(MembersExposingConnectionTypes(typeof(ProcedureCall)));

    [Fact]
    public void ProcedureGatewayBase_ExposesNoConnectionOrTransactionMember() =>
        Assert.Empty(MembersExposingConnectionTypes(typeof(ProcedureGatewayBase)));

    [Fact]
    public void ProcedureExecutor_PublicSurface_AcceptsNoConnectionOrTransaction()
    {
        var publicOnly = MembersExposingConnectionTypes(typeof(ProcedureExecutor), publicOnly: true);

        Assert.Empty(publicOnly);
    }

    [Fact]
    public void MapOutcome_KnownValues_AreMapped_UnknownIsUnexpected()
    {
        var gateway = new ProbeGateway(Executor(new CountingFactory()));

        Assert.True(gateway.Map(0).IsSuccess);
        Assert.Equal("Probe.Missing", gateway.Map(1).Error.Code);
        Assert.Equal("Common.Unexpected", gateway.Map(77).Error.Code);
    }

    [Fact]
    public async Task Gateway_ExecuteAsync_GoesThroughTheExecutor()
    {
        var factory = new CountingFactory();
        var gateway = new ProbeGateway(Executor(factory));

        var result = await gateway.Run(Call(), CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(1, factory.Calls);
    }

    [Fact]
    public void ProcedureResult_Lookups_NormalizeNamesAndTypes()
    {
        var outputs = new Dictionary<string, object?>
        {
            ["@Deleted"] = 5,
            ["@Outcome"] = (byte)2,
            ["@Note"] = null
        };
        var result = new ProcedureResult(outputs, new List<int> { 1, 2 });

        Assert.True(result.TryGetOutput<int>("Deleted", out var deleted));
        Assert.Equal(5, deleted);
        Assert.True(result.TryGetOutput<byte>("@Outcome", out var outcome));
        Assert.Equal((byte)2, outcome);
        Assert.False(result.TryGetOutput<int>("Outcome", out _));
        Assert.False(result.TryGetOutput<string>("Note", out _));
        Assert.True(result.HasOutput("Note"));
        Assert.False(result.HasOutput("Missing"));
        Assert.True(result.TryGetRows<List<int>>(out var rows));
        Assert.Equal(2, rows.Count);
        Assert.False(ProcedureResult.Empty.TryGetRows<List<int>>(out _));
    }

    private static List<string> MembersExposingConnectionTypes(Type type, bool publicOnly = false)
    {
        var forbidden = new[]
        {
            typeof(DbConnection), typeof(DbTransaction), typeof(SqlConnection), typeof(SqlTransaction),
            typeof(System.Data.IDbConnection), typeof(System.Data.IDbTransaction)
        };

        bool IsForbidden(Type t) => forbidden.Any(f => f.IsAssignableFrom(t) || t.IsAssignableFrom(f) && t != typeof(object));

        var flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly | BindingFlags.Public;
        if (!publicOnly) flags |= BindingFlags.NonPublic;

        var offenders = new List<string>();

        foreach (var field in type.GetFields(flags))
            if (IsForbidden(field.FieldType)) offenders.Add("field " + field.Name);

        foreach (var property in type.GetProperties(flags))
            if (IsForbidden(property.PropertyType)) offenders.Add("property " + property.Name);

        foreach (var method in type.GetMethods(flags).Cast<MethodBase>().Concat(type.GetConstructors(flags)))
        {
            if (method is MethodInfo info && IsForbidden(info.ReturnType) && info.ReturnType != typeof(void))
                offenders.Add("return of " + method.Name);

            foreach (var parameter in method.GetParameters())
                if (IsForbidden(parameter.ParameterType)) offenders.Add($"{method.Name}({parameter.Name})");
        }

        return offenders;
    }
}
