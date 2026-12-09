namespace NexusCommerce.Api.Configuration;

/// <summary>Empty AllowedOrigins means NO cross-origin access. "*" is rejected by validation.</summary>
public sealed class CorsOptions
{
    public const string SectionName = "Cors";
    public const string PolicyName = "Frontend";

    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}
