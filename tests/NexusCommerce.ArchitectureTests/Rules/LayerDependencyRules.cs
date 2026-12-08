namespace NexusCommerce.ArchitectureTests.Rules
{
    [Trait("Layer", "Architecture")]
    [Trait("Module", "Foundation")]
    public class LayerDependencyRules
    {
        private static readonly string[] EfAndSql =
        {
        "Microsoft.EntityFrameworkCore",
        "Microsoft.Data.SqlClient",
        "System.Data.SqlClient"
    };

        private static readonly string[] AspNet =
        {
        "Microsoft.AspNetCore"
    };

        // AR-01
        [Fact]
        public void Domain_DoesNotReference_OtherLayersEfCoreOrAspNet()
        {
            var refs = ArchitectureAssemblies.ReferencedNames(ArchitectureAssemblies.Domain);
            var forbidden = new[]
            {
            ArchitectureAssemblies.ApplicationName,
            ArchitectureAssemblies.InfrastructureName,
            ArchitectureAssemblies.ApiName
        }.Concat(EfAndSql).Concat(AspNet).ToArray();

            var violations = refs.Where(r => ArchitectureAssemblies.StartsWithAny(r, forbidden)).ToList();
            Assert.True(violations.Count == 0, "Domain leak: " + string.Join(", ", violations));
        }

        // AR-02
        [Fact]
        public void Application_DoesNotReference_InfrastructureApiEfSqlOrAspNet()
        {
            var refs = ArchitectureAssemblies.ReferencedNames(ArchitectureAssemblies.Application);
            var forbidden = new[]
            {
            ArchitectureAssemblies.InfrastructureName,
            ArchitectureAssemblies.ApiName
        }.Concat(EfAndSql).Concat(AspNet).ToArray();

            var violations = refs.Where(r => ArchitectureAssemblies.StartsWithAny(r, forbidden)).ToList();
            Assert.True(violations.Count == 0, "Application leak: " + string.Join(", ", violations));
        }

        // AR-03
        [Fact]
        public void DataAccessTypes_AreNotReferencedOutsideInfrastructure()
        {
            var outside = new[]
            {
            ArchitectureAssemblies.Domain,
            ArchitectureAssemblies.Application,
            ArchitectureAssemblies.Api
        };

            var violations = outside
                .SelectMany(a => ArchitectureAssemblies.ReferencedNames(a).Where(r => ArchitectureAssemblies.StartsWithAny(r, EfAndSql)).Select(r => $"{a.GetName().Name} -> {r}"))
                .ToList();

            Assert.True(violations.Count == 0, "Data access leak: " + string.Join(", ", violations));
        }
    }


}
