using System.Reflection;

namespace NexusCommerce.ArchitectureTests.Rules
{
    [Trait("Layer", "Architecture")]
    [Trait("Module", "Foundation")]
    public class ApiDomainAccessRules
    {
        private const string AllowedDomainNamespace = "NexusCommerce.Domain.SharedKernel";

        // AR-04: Api may use only NexusCommerce.Domain.SharedKernel from Domain.
        // S-01 skeleton: checks base types, fields, properties and method signatures of Api types.
        // Method-body usage is out of scope for reflection and is reviewed by the Plan Reviewer.
        [Fact]
        public void Api_UsesOnlySharedKernelFromDomain()
        {
            var domain = ArchitectureAssemblies.Domain;
            var violations = new List<string>();

            foreach (var type in ArchitectureAssemblies.Api.GetTypes())
            {
                foreach (var used in SignatureTypes(type))
                {
                    if (used.Assembly == domain && !IsAllowed(used))
                        violations.Add($"{type.FullName} uses {used.FullName}");
                }
            }

            Assert.True(violations.Count == 0, "Domain leak into Api: " + string.Join("; ", violations));
        }

        private static bool IsAllowed(Type t) =>
            t.Namespace is not null &&
            (t.Namespace == AllowedDomainNamespace || t.Namespace.StartsWith(AllowedDomainNamespace + ".", StringComparison.Ordinal));

        private static IEnumerable<Type> SignatureTypes(Type type)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            if (type.BaseType is not null) foreach (var t in Expand(type.BaseType)) yield return t;
            foreach (var i in type.GetInterfaces()) foreach (var t in Expand(i)) yield return t;
            foreach (var f in type.GetFields(flags)) foreach (var t in Expand(f.FieldType)) yield return t;
            foreach (var p in type.GetProperties(flags)) foreach (var t in Expand(p.PropertyType)) yield return t;
            foreach (var m in type.GetMethods(flags))
            {
                foreach (var t in Expand(m.ReturnType)) yield return t;
                foreach (var prm in m.GetParameters()) foreach (var t in Expand(prm.ParameterType)) yield return t;
            }
        }

        private static IEnumerable<Type> Expand(Type type)
        {
            if (type.HasElementType && type.GetElementType() is { } element)
            {
                foreach (var t in Expand(element)) yield return t;
                yield break;
            }

            yield return type;

            if (type.IsGenericType)
                foreach (var arg in type.GetGenericArguments()) foreach (var t in Expand(arg)) yield return t;
        }
    }


}
