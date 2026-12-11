using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NexusCommerce.ArchitectureTests.Rules;
using NexusCommerce.Infrastructure.Persistence;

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



[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class ForbiddenMembersRules
{
    private static readonly string[] TransactionTypeNames = { "TransactionScope", "CommittableTransaction", "TransactionOptions" };
    private static readonly string[] MigrationMethodNames = { "Migrate", "MigrateAsync", "EnsureCreated", "EnsureCreatedAsync" };

    // AR-05: owner-prohibited members (referencing System.Transactions through a dependency is allowed)
    [Fact]
    public void SourceCode_DoesNotUseForbiddenMembers()
    {
        var violations = new List<string>();

        void Scan(System.Reflection.Assembly assembly, bool noGuidNewGuid)
        {
            foreach (var type in IlScanner.SafeTypes(assembly).Where(t => !IlScanner.IsGenerated(t)))
            {
                var inCompositionRoot = assembly == ArchitectureAssemblies.Api && IlScanner.RootType(type).Name == "Program";

                foreach (var method in IlScanner.MethodsOf(type))
                {
                    foreach (var callee in IlScanner.CalledMethods(method))
                    {
                        var reason = Violation(callee, noGuidNewGuid, inCompositionRoot);
                        if (reason is not null)
                        {
                            violations.Add($"{type.FullName}.{method.Name} -> {reason}");
                        }
                    }
                }
            }
        }

        Scan(ArchitectureAssemblies.Domain, noGuidNewGuid: true);
        Scan(ArchitectureAssemblies.Application, noGuidNewGuid: true);
        Scan(ArchitectureAssemblies.Infrastructure, noGuidNewGuid: false);
        Scan(ArchitectureAssemblies.Api, noGuidNewGuid: false);

        Assert.True(violations.Count == 0, "Forbidden member use: " + string.Join("; ", violations.Distinct()));
    }

    internal static string? Violation(MethodBase callee, bool noGuidNewGuid, bool inCompositionRoot)
    {
        var declaring = callee.DeclaringType;
        if (declaring is null) return null;

        if (declaring.Namespace == "System.Transactions" && TransactionTypeNames.Contains(declaring.Name))
            return $"{declaring.Name}.{callee.Name}";

        if (declaring.FullName == "System.Transactions.Transaction" && callee.Name == "get_Current")
            return "Transaction.Current";

        if ((declaring.Namespace ?? string.Empty).StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) &&
            MigrationMethodNames.Contains(callee.Name))
            return $"{declaring.Name}.{callee.Name}";

        if (noGuidNewGuid && declaring == typeof(Guid) && callee.Name == "NewGuid")
            return "Guid.NewGuid";

        if (!inCompositionRoot &&
            (declaring == typeof(DateTime) || declaring == typeof(DateTimeOffset)) &&
            (callee.Name == "get_UtcNow" || callee.Name == "get_Now"))
            return $"{declaring.Name}.{callee.Name.Replace("get_", string.Empty)}";

        return null;
    }

    // negative controls: a scanner that silently finds nothing would make AR-05 worthless
    private static class Probe
    {
        public static object Bad()
        {
            var id = Guid.NewGuid();
            var now = DateTime.UtcNow;
            var scope = new System.Transactions.TransactionScope();
            var current = System.Transactions.Transaction.Current;
            return (id, now, scope, current);
        }

        public static object Good() => Guid.CreateVersion7();
    }

    [Fact]
    public void Scanner_DetectsEachForbiddenMember()
    {
        var found = IlScanner.CalledMethods(typeof(Probe).GetMethod(nameof(Probe.Bad))!)
            .Select(c => Violation(c, noGuidNewGuid: true, inCompositionRoot: false))
            .Where(v => v is not null)
            .ToList();

        Assert.Contains("Guid.NewGuid", found);
        Assert.Contains("DateTime.UtcNow", found);
        Assert.Contains("Transaction.Current", found);
        Assert.Contains(found, v => v!.StartsWith("TransactionScope"));
    }

    [Fact]
    public void Scanner_DoesNotFlagAllowedCalls() =>
        Assert.DoesNotContain(
            IlScanner.CalledMethods(typeof(Probe).GetMethod(nameof(Probe.Good))!)
                .Select(c => Violation(c, noGuidNewGuid: true, inCompositionRoot: false)),
            v => v is not null);

    [Fact]
    public void CompositionRoot_IsAllowedToUseTheClock() =>
        Assert.Null(Violation(typeof(DateTime).GetProperty(nameof(DateTime.UtcNow))!.GetMethod!, true, inCompositionRoot: true));
}


[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class AsyncCancellationRules
{
    /// <summary>Must stay empty (plan AR-09).</summary>
    private static readonly string[] Exemptions = Array.Empty<string>();

    // AR-09
    [Fact]
    public void AsyncMethods_InApplicationAndInfrastructure_TakeACancellationTokenLast()
    {
        var violations = new List<string>();

        foreach (var assembly in new[] { ArchitectureAssemblies.Application, ArchitectureAssemblies.Infrastructure })
        {
            foreach (var type in IlScanner.SafeTypes(assembly).Where(t => !IlScanner.IsGenerated(t)))
            {
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic |
                                                        BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                {
                    if (!method.Name.EndsWith("Async", StringComparison.Ordinal)) continue;
                    if (method.GetCustomAttributes(typeof(System.Runtime.CompilerServices.CompilerGeneratedAttribute), false).Length > 0) continue;
                    if (Exemptions.Contains($"{type.FullName}.{method.Name}")) continue;

                    if (!EndsWithCancellationToken(method))
                    {
                        violations.Add($"{type.FullName}.{method.Name}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, "Async methods without a trailing CancellationToken: " + string.Join("; ", violations));
    }

    // AR-09 (controllers: vacuous now, guards later modules)
    [Fact]
    public void ControllerActions_ReturningTasks_TakeACancellationTokenLast()
    {
        var violations = new List<string>();

        foreach (var controller in IlScanner.SafeTypes(ArchitectureAssemblies.Api)
                     .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t)))
        {
            foreach (var action in controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                         .Where(m => !m.IsSpecialName && typeof(Task).IsAssignableFrom(m.ReturnType)))
            {
                if (!EndsWithCancellationToken(action)) violations.Add($"{controller.FullName}.{action.Name}");
            }
        }

        Assert.True(violations.Count == 0, "Controller actions without a trailing CancellationToken: " + string.Join("; ", violations));
    }

    private static bool EndsWithCancellationToken(MethodInfo method)
    {
        var parameters = method.GetParameters();
        return parameters.Length > 0 && parameters[^1].ParameterType == typeof(CancellationToken);
    }

    private sealed class Probe
    {
        public Task GoodAsync(int x, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task BadAsync(CancellationToken cancellationToken, int x) => Task.CompletedTask;
    }

    [Fact]
    public void Check_DistinguishesGoodFromBad()
    {
        Assert.True(EndsWithCancellationToken(typeof(Probe).GetMethod(nameof(Probe.GoodAsync))!));
        Assert.False(EndsWithCancellationToken(typeof(Probe).GetMethod(nameof(Probe.BadAsync))!));
    }
}

[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class ControllerAuthorizationRules
{
    // AR-06 (vacuous now; guards every later module)
    [Fact]
    public void EveryControllerAction_DeclaresAuthorizeOrAllowAnonymous()
    {
        var violations = new List<string>();

        foreach (var controller in IlScanner.SafeTypes(ArchitectureAssemblies.Api)
                     .Where(t => t.IsClass && !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t)))
        {
            foreach (var action in ActionsOf(controller))
            {
                if (!HasAuthorization(controller, action)) violations.Add($"{controller.FullName}.{action.Name}");
            }
        }

        Assert.True(violations.Count == 0, "Actions without [Authorize]/[AllowAnonymous]: " + string.Join("; ", violations));
    }

    internal static IEnumerable<MethodInfo> ActionsOf(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null);

    internal static bool HasAuthorization(Type controller, MethodInfo action) =>
        action.GetCustomAttributes<AuthorizeAttribute>(true).Any() ||
        action.GetCustomAttributes<AllowAnonymousAttribute>(true).Any() ||
        controller.GetCustomAttributes<AuthorizeAttribute>(true).Any() ||
        controller.GetCustomAttributes<AllowAnonymousAttribute>(true).Any();

    private sealed class NoAuth : ControllerBase { public IActionResult Get() => Ok(); }

    [Authorize]
    private sealed class ClassAuth : ControllerBase { public IActionResult Get() => Ok(); }

    private sealed class ActionAnon : ControllerBase { [AllowAnonymous] public IActionResult Get() => Ok(); }

    [Fact]
    public void Check_DetectsMissingAndPresentAttributes()
    {
        Assert.False(HasAuthorization(typeof(NoAuth), typeof(NoAuth).GetMethod("Get")!));
        Assert.True(HasAuthorization(typeof(ClassAuth), typeof(ClassAuth).GetMethod("Get")!));
        Assert.True(HasAuthorization(typeof(ActionAnon), typeof(ActionAnon).GetMethod("Get")!));
    }
}

[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class GuestHashRules
{
    private const string Forbidden = "GuestAccessTokenHash";

    // AR-07 (PD-08): no CLR type named Order exposes the column
    [Fact]
    public void NoOrderType_HasAGuestAccessTokenHashProperty()
    {
        var offenders = new[]
            {
                ArchitectureAssemblies.Domain, ArchitectureAssemblies.Application,
                ArchitectureAssemblies.Infrastructure, ArchitectureAssemblies.Api
            }
            .SelectMany(IlScanner.SafeTypes)
            .Where(t => t.Name == "Order")
            .Where(t => t.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .Any(p => p.Name == Forbidden))
            .Select(t => t.FullName)
            .ToList();

        Assert.Empty(offenders);
    }

    // AR-07: no byte[] property named *Hash* on any Application or Api type (DTOs and requests)
    [Fact]
    public void NoDto_ExposesAByteArrayHash()
    {
        var offenders = new[] { ArchitectureAssemblies.Application, ArchitectureAssemblies.Api }
            .SelectMany(IlScanner.SafeTypes)
            .SelectMany(t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(p => p.PropertyType == typeof(byte[]) && p.Name.Contains("Hash", StringComparison.OrdinalIgnoreCase))
                .Select(p => $"{t.FullName}.{p.Name}"))
            .ToList();

        Assert.Empty(offenders);
    }

    // AR-07: the EF model of both contexts never maps the column
    [Theory]
    [InlineData(typeof(NexusAppDbContext))]
    [InlineData(typeof(NexusOpsDbContext))]
    public void EfModel_NeverMapsTheGuestHash(Type contextType)
    {
        var builder = (DbContextOptionsBuilder)Activator.CreateInstance(
            typeof(DbContextOptionsBuilder<>).MakeGenericType(contextType))!;
        builder.UseSqlServer("Server=.;Database=Probe;Connect Timeout=5");

        using var context = (DbContext)Activator.CreateInstance(contextType, builder.Options)!;

        var mapped = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetProperties().Select(p => (Entity: e.ClrType.Name, Property: p.Name)))
            .Where(x => x.Property == Forbidden);

        Assert.Empty(mapped);
    }
}

/// <summary>
/// Allow-list of module-to-module arrows, copied from Nexus_Commerce_Module_Dependency_Map.md by each module plan.
/// Foundation has none: it is empty on purpose. A module's namespace is NexusCommerce.Application.&lt;Module&gt;.
/// </summary>
internal static class ModuleDependencies
{
    /// <summary>"Cart" -> modules it may reference. Add entries only from the approved dependency map.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Allowed =
        new Dictionary<string, string[]>(StringComparer.Ordinal);

    /// <summary>Namespaces under Application that every module may use.</summary>
    public static readonly string[] Shared = { "Abstractions" };
}

[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class ModuleDependencyRules
{
    private const string Prefix = "NexusCommerce.Application.";

    // AR-08: the rule exists, reads ModuleDependencies, and is vacuous until modules appear
    [Fact]
    public void ApplicationModules_OnlyReferenceAllowedModules()
    {
        var violations = new List<string>();

        foreach (var type in IlScanner.SafeTypes(ArchitectureAssemblies.Application).Where(t => !IlScanner.IsGenerated(t)))
        {
            var owner = ModuleOf(type);
            if (owner is null) continue;

            var allowed = ModuleDependencies.Allowed.TryGetValue(owner, out var list) ? list : Array.Empty<string>();

            foreach (var used in SignatureTypes(type))
            {
                var other = ModuleOf(used);
                if (other is null || other == owner || allowed.Contains(other)) continue;
                violations.Add($"{type.FullName} ({owner}) -> {used.FullName} ({other})");
            }
        }

        Assert.True(violations.Count == 0, "Module coupling not in the allow-list: " + string.Join("; ", violations));
    }

    [Fact]
    public void AllowList_HasNoSelfOrUnknownReferences()
    {
        foreach (var (module, targets) in ModuleDependencies.Allowed)
        {
            Assert.DoesNotContain(module, targets);
            Assert.All(targets, t => Assert.True(ModuleDependencies.Allowed.ContainsKey(t),
                $"{module} allows {t}, which is not a module in the list."));
        }
    }

    [Fact]
    public void AllowList_HasNoCycles()
    {
        var state = new Dictionary<string, int>();

        bool HasCycle(string node)
        {
            if (state.TryGetValue(node, out var s)) return s == 1;
            state[node] = 1;
            foreach (var next in ModuleDependencies.Allowed.GetValueOrDefault(node, Array.Empty<string>()))
            {
                if (HasCycle(next)) return true;
            }

            state[node] = 2;
            return false;
        }

        Assert.DoesNotContain(ModuleDependencies.Allowed.Keys, HasCycle);
    }

    internal static string? ModuleOf(Type type)
    {
        var ns = type.Namespace;
        if (ns is null || !ns.StartsWith(Prefix, StringComparison.Ordinal)) return null;

        var module = ns[Prefix.Length..].Split('.')[0];
        return ModuleDependencies.Shared.Contains(module) ? null : module;
    }

    private static IEnumerable<Type> SignatureTypes(Type type)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                   BindingFlags.Static | BindingFlags.DeclaredOnly;

        IEnumerable<Type> Expand(Type t)
        {
            if (t.HasElementType && t.GetElementType() is { } element)
            {
                foreach (var e in Expand(element)) yield return e;
                yield break;
            }

            yield return t;
            if (t.IsGenericType)
                foreach (var arg in t.GetGenericArguments())
                    foreach (var e in Expand(arg)) yield return e;
        }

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
}

