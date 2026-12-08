namespace NexusCommerce.ArchitectureTests.Rules
{
    [Trait("Layer", "Architecture")]
    [Trait("Module", "Foundation")]
    public class ProhibitedToolsRules
    {
        private static readonly string[] ProhibitedAssemblyPrefixes =
        {
        "MediatR",
        "AutoMapper",
        "MassTransit",
        "StackExchange.Redis",
        "FluentValidation",
        "FluentAssertions",
        "Moq",
        "NSubstitute",
        "NetArchTest"
    };

        // AR-05 (S-01 skeleton, assembly-reference part only).
        // The member scan for TransactionScope, CommittableTransaction, TransactionOptions,
        // Transaction.Current, Migrate/EnsureCreated, Guid.NewGuid in Domain/Application and
        // DateTime.UtcNow/Now outside the composition root needs IL inspection.
        // It is completed in S-14 once there is real code to scan. This is a known S-01 partial.
        [Fact]
        public void SourceAssemblies_DoNotReference_ProhibitedLibraries()
        {
            var assemblies = new[]
            {
            ArchitectureAssemblies.Domain,
            ArchitectureAssemblies.Application,
            ArchitectureAssemblies.Infrastructure,
            ArchitectureAssemblies.Api
        };

            var violations = assemblies
                .SelectMany(a => ArchitectureAssemblies.ReferencedNames(a)
                    .Where(r => ArchitectureAssemblies.StartsWithAny(r, ProhibitedAssemblyPrefixes))
                    .Select(r => $"{a.GetName().Name} -> {r}"))
                .ToList();

            Assert.True(violations.Count == 0, "Prohibited library referenced: " + string.Join("; ", violations));
        }
    }


}
