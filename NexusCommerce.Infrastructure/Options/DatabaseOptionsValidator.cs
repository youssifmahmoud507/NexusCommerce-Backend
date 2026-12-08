using Microsoft.Extensions.Options;
using NexusCommerce.Infrastructure.Persistence.Connections;

namespace NexusCommerce.Infrastructure.Options;

/// <summary>
/// Reports configuration problems as a failed validation result. Messages never contain
/// connection strings, user names or passwords.
/// </summary>
public sealed class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
{
    public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
    {
        var failures = new List<string>();

        var isTesting = IsEnvironment(options.EnvironmentName, DatabaseOptions.TestingEnvironment);
        var trustCertificateAllowed = isTesting ||
                                      IsEnvironment(options.EnvironmentName, DatabaseOptions.DevelopmentEnvironment);

        CheckConnectionString(options.AppConnectionString, "ConnectionStrings:NexusApp", trustCertificateAllowed, failures);
        CheckConnectionString(options.OpsConnectionString, "ConnectionStrings:NexusOps", trustCertificateAllowed, failures);

        if (!isTesting && !string.IsNullOrWhiteSpace(options.AppConnectionString) && !string.IsNullOrWhiteSpace(options.OpsConnectionString) && string.Equals(options.AppConnectionString.Trim(), options.OpsConnectionString.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("ConnectionStrings:NexusApp and ConnectionStrings:NexusOps must be different (one principal each).");
        }

        if (options.CommandTimeoutSeconds < 1 || options.CommandTimeoutSeconds > 300)
            failures.Add("Database:CommandTimeoutSeconds must be between 1 and 300.");

        if (options.ConnectTimeoutSeconds < 5 || options.ConnectTimeoutSeconds > 60)
            failures.Add("Database:ConnectTimeoutSeconds must be between 5 and 60.");

        if (options.RetryMaxAttempts < 1 || options.RetryMaxAttempts > 10)
            failures.Add("Database:RetryMaxAttempts must be between 1 and 10.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }

    private static void CheckConnectionString(string? value, string key, bool trustCertificateAllowed, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            failures.Add($"{key} is missing.");
            return;
        }

        var builder = ConnectionStringNormalizer.TryParse(value);
        if (builder is null)
        {
            failures.Add($"{key} is not a valid connection string.");
            return;
        }

        if (builder.TrustServerCertificate && !trustCertificateAllowed)
            failures.Add($"{key} must not set TrustServerCertificate=True outside Development and Testing.");
    }

    private static bool IsEnvironment(string? actual, string expected) =>
        string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
}
