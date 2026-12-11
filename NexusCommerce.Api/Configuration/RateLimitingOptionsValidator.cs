using Microsoft.Extensions.Options;

namespace NexusCommerce.Api.Configuration;

public sealed class RateLimitingOptionsValidator : IValidateOptions<RateLimitingOptions>
{
    public ValidateOptionsResult Validate(string? name, RateLimitingOptions o)
    {
        var failures = new List<string>();

        Check(o.AnonymousPermitLimit, 1, 100_000, "RateLimiting:AnonymousPermitLimit", failures);
        Check(o.AuthenticatedPermitLimit, 1, 100_000, "RateLimiting:AuthenticatedPermitLimit", failures);
        Check(o.StrictPermitLimit, 1, 100_000, "RateLimiting:StrictPermitLimit", failures);
        Check(o.AnonymousWindowSeconds, 1, 3600, "RateLimiting:AnonymousWindowSeconds", failures);
        Check(o.AuthenticatedWindowSeconds, 1, 3600, "RateLimiting:AuthenticatedWindowSeconds", failures);
        Check(o.StrictWindowSeconds, 1, 3600, "RateLimiting:StrictWindowSeconds", failures);

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static void Check(int value, int min, int max, string key, List<string> failures)
    {
        if (value < min || value > max) failures.Add($"{key} must be between {min} and {max}.");
    }
}
