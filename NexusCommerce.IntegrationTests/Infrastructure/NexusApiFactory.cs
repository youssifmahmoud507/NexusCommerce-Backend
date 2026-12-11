using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NexusCommerce.Infrastructure.Health;
using NexusCommerce.IntegrationTests.Api.Host;

namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>The application started in memory, without a database. The database probe is a fake.</summary>
public sealed class NexusApiFactory : WebApplicationFactory<Program>
{
    public string EnvironmentName { get; init; } = "Testing";

    public bool UseTestAuthentication { get; init; }

    public Dictionary<string, string?> Settings { get; } = new();

    internal FakeDatabaseProbe Probe { get; } = new();

    public CapturingLoggerProvider Logs { get; } = new();

    public SlowProbe Slow { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(EnvironmentName);

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:NexusApp"] = "Server=localhost;Database=Nexus;User ID=nexus_app;Password=host-test-only-1;Connect Timeout=5",
            ["ConnectionStrings:NexusOps"] = "Server=localhost;Database=Nexus;User ID=nexus_ops;Password=host-test-only-2;Connect Timeout=5",
            ["Nexus:EnvironmentName"] = EnvironmentName
        };
        foreach (var setting in Settings) settings[setting.Key] = setting.Value;

        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
        builder.ConfigureLogging(logging => logging.AddProvider(Logs));

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IDatabaseProbe>();
            services.AddSingleton<IDatabaseProbe>(Probe);
            services.AddSingleton(Slow);
            services.AddSingleton<IStartupFilter, TestRemoteIpStartupFilter>();
            services.AddControllers().AddApplicationPart(typeof(HostTestController).Assembly);

            if (UseTestAuthentication)
            {
                services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(TestAuthenticationHandler.SchemeName, _ => { });
                services.PostConfigure<AuthenticationOptions>(options =>
                {
                    options.DefaultScheme = TestAuthenticationHandler.SchemeName;
                    options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
                    options.DefaultForbidScheme = TestAuthenticationHandler.SchemeName;
                });
            }
        });
    }
}

