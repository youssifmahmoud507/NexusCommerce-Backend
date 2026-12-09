namespace NexusCommerce.IntegrationTests.Infrastructure;

public sealed class RequiresDatabaseTheoryAttribute : TheoryAttribute
{
    public RequiresDatabaseTheoryAttribute()
    {
        if (!DatabaseEnvironment.AnyConfigured) Skip = DatabaseEnvironment.SkipReason;
    }
}

