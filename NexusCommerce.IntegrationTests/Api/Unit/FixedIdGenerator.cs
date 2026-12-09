using NexusCommerce.Application.Abstractions.Ids;

namespace NexusCommerce.IntegrationTests.Api.Unit;

internal sealed class FixedIdGenerator : IIdGenerator
{
    private readonly Guid _id;

    public FixedIdGenerator(Guid id) => _id = id;

    public Guid NewId() => _id;
}
