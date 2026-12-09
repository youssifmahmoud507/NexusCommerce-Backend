using Microsoft.Extensions.Options;

namespace NexusCommerce.Api.Configuration;

public sealed class CorsOptionsValidator : IValidateOptions<CorsOptions>
{
    public ValidateOptionsResult Validate(string? name, CorsOptions options)
    {
        var failures = new List<string>();

        foreach (var origin in options.AllowedOrigins ?? Array.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(origin))
            {
                failures.Add("Cors:AllowedOrigins contains an empty entry.");
            }
            else if (origin.Contains('*'))
            {
                failures.Add("Cors:AllowedOrigins must not contain wildcards ('*').");
            }
            else if (!IsExactOrigin(origin))
            {
                failures.Add($"Cors:AllowedOrigins entry '{origin}' must be an exact origin such as https://app.example.com (lowercase, no path, no trailing slash).");
            }
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static bool IsExactOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
        string.IsNullOrEmpty(uri.UserInfo) &&
        uri.PathAndQuery == "/" &&
        string.IsNullOrEmpty(uri.Fragment) &&
        string.Equals(uri.GetLeftPart(UriPartial.Authority), origin, StringComparison.Ordinal);
}
