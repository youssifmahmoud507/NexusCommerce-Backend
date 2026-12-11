namespace NexusCommerce.Api.Configuration;

public sealed class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public int AnonymousPermitLimit { get; set; } = 60;
    public int AnonymousWindowSeconds { get; set; } = 60;
    public int AuthenticatedPermitLimit { get; set; } = 300;
    public int AuthenticatedWindowSeconds { get; set; } = 60;
    public int StrictPermitLimit { get; set; } = 10;
    public int StrictWindowSeconds { get; set; } = 60;
}
