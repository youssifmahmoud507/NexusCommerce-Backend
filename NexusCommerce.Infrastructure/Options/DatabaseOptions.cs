using System;
using System.Collections.Generic;
using System.Text;

namespace NexusCommerce.Infrastructure.Options;

/// <summary>
/// Database settings. The two connection strings are NOT read from appsettings: S-08 fills them
/// from ConnectionStrings:NexusApp / ConnectionStrings:NexusOps (user-secrets or environment variables).
/// </summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string DevelopmentEnvironment = "Development";
    public const string TestingEnvironment = "Testing";

    public int CommandTimeoutSeconds { get; set; } = 30;

    public int ConnectTimeoutSeconds { get; set; } = 15;

    public int RetryMaxAttempts { get; set; } = 5;

    /// <summary>ConnectionStrings:NexusApp (principal nexus_app).</summary>
    public string? AppConnectionString { get; set; }

    /// <summary>ConnectionStrings:NexusOps (principal nexus_ops).</summary>
    public string? OpsConnectionString { get; set; }

    /// <summary>Defaults to the strictest value. S-08 sets it from the host environment.</summary>
    public string EnvironmentName { get; set; } = "Production";
}
