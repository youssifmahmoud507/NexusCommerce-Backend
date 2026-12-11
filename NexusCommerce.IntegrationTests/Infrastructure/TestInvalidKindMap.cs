using NexusCommerce.Domain.SharedKernel;
using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>A test-only map for DB-09: registers 52214 with test evidence.</summary>
internal sealed class TestInvalidKindMap : ISqlErrorMap
{
    public IReadOnlyList<SqlErrorMapping> Mappings { get; } = new[]
    {
        new SqlErrorMapping(52214, "Test.InvalidKind", ErrorType.BusinessRule, "The kind is not valid.",
            "TEST ONLY: sql/36_procedures_fulfillment.sql:214-219 (usp_ListFulfillmentExceptions @Kind check)")
    };
}

