namespace NexusCommerce.IntegrationTests.Api.Host;

public sealed record JsonSample(SampleKind Kind, decimal Amount, DateTime At, string? Note);
