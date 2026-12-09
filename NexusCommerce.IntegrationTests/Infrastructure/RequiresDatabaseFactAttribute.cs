namespace NexusCommerce.IntegrationTests.Infrastructure;

/// <summary>A test that needs a database: skipped, with the reason, when none is configured. Never reported as passed.</summary>
public sealed class RequiresDatabaseFactAttribute : FactAttribute
{
    public RequiresDatabaseFactAttribute()
    {
        if (!DatabaseEnvironment.AnyConfigured) Skip = DatabaseEnvironment.SkipReason;
    }
}

