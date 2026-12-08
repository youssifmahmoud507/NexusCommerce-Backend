using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace NexusCommerce.ArchitectureTests.Rules
{
    internal static class ArchitectureAssemblies
    {
        public const string DomainName = "NexusCommerce.Domain";
        public const string ApplicationName = "NexusCommerce.Application";
        public const string InfrastructureName = "NexusCommerce.Infrastructure";
        public const string ApiName = "NexusCommerce.Api";

        public static Assembly Domain => Load(DomainName);
        public static Assembly Application => Load(ApplicationName);
        public static Assembly Infrastructure => Load(InfrastructureName);
        public static Assembly Api => Load(ApiName);

        public static IReadOnlyList<string> ReferencedNames(Assembly assembly) =>[.. assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty)];

        public static bool StartsWithAny(string name, IEnumerable<string> prefixes) => prefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        private static Assembly Load(string name) => Assembly.Load(new AssemblyName(name));
    }

}
