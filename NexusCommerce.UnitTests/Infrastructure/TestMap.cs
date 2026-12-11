using NexusCommerce.Infrastructure.Procedures;

namespace NexusCommerce.UnitTests.Infrastructure;

internal sealed class TestMap(params SqlErrorMapping[] mappings) : ISqlErrorMap
{
    public IReadOnlyList<SqlErrorMapping> Mappings { get; } = mappings;
}

