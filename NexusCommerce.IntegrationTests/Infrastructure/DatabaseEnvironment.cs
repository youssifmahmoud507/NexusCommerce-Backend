namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>
/// Reads the test connection strings from environment variables (never committed):
/// NEXUS_TEST_APP_CS_RCSI_OFF / _OPS_ / _OWNER_ and the same three with _RCSI_ON.
/// The owner connection is used only to observe (metadata), never to create business data.
/// </summary>
public static class DatabaseEnvironment
{
    public const string SkipReason =
        "No test database configured. Set NEXUS_TEST_APP_CS_RCSI_OFF, NEXUS_TEST_OPS_CS_RCSI_OFF and " +
        "NEXUS_TEST_OWNER_CS_RCSI_OFF (and/or the _RCSI_ON variables). See docs/LocalSetup.md.";

    public static IReadOnlyList<DatabaseConnections> Configured { get; } = Load();

    public static bool AnyConfigured => Configured.Count > 0;

    private static List<DatabaseConnections> Load()
    {
        var list = new List<DatabaseConnections>();

        foreach (var mode in new[] { RcsiMode.Off, RcsiMode.On })
        {
            var suffix = mode == RcsiMode.Off ? "RCSI_OFF" : "RCSI_ON";
            var app = Environment.GetEnvironmentVariable($"NEXUS_TEST_APP_CS_{suffix}");
            var ops = Environment.GetEnvironmentVariable($"NEXUS_TEST_OPS_CS_{suffix}");
            var owner = Environment.GetEnvironmentVariable($"NEXUS_TEST_OWNER_CS_{suffix}");

            if (!string.IsNullOrWhiteSpace(app) && !string.IsNullOrWhiteSpace(ops) && !string.IsNullOrWhiteSpace(owner))
            {
                list.Add(new DatabaseConnections(mode, app, ops, owner));
            }
        }

        return list;
    }

    public static DatabaseConnections For(RcsiMode mode) => Configured.First(c => c.Mode == mode);
}

