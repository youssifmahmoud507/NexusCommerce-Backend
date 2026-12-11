using System.Reflection;
using Microsoft.EntityFrameworkCore;

namespace NexusCommerce.ArchitectureTests.Rules;

/// <summary>
/// SEC-M01-008: the write guard, the UTC guard and the interceptor only see tracked changes in SaveChanges.
/// Set-based EF writes and raw SQL bypass them. None is used today; this rule keeps it that way.
/// Database grants remain the real control (defense in depth).
/// </summary>
[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class EfBypassRules
{
    private static readonly HashSet<string> BypassMethodNames = new(StringComparer.Ordinal)
    {
        "ExecuteUpdate", "ExecuteUpdateAsync", "ExecuteDelete", "ExecuteDeleteAsync",
        "ExecuteSql", "ExecuteSqlAsync", "ExecuteSqlRaw", "ExecuteSqlRawAsync",
        "ExecuteSqlInterpolated", "ExecuteSqlInterpolatedAsync",
        "FromSql", "FromSqlRaw", "FromSqlInterpolated",
        "SqlQuery", "SqlQueryRaw"
    };

    /// <summary>The two classes that may talk to SQL directly (the procedure executor and the readiness probe).</summary>
    private static readonly string[] AllowedRootTypes = { "ProcedureExecutor", "DatabaseProbe" };

    internal static string? Violation(MethodBase callee)
    {
        var declaring = callee.DeclaringType;
        if (declaring is null) return null;

        return (declaring.Namespace ?? string.Empty).StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) &&
               BypassMethodNames.Contains(callee.Name)
            ? $"{declaring.Name}.{callee.Name}"
            : null;
    }

    [Fact]
    public void SourceCode_DoesNotUseEfSetBasedWritesOrRawSql_OutsideTheAllowedClasses()
    {
        var violations = new List<string>();

        foreach (var assembly in new[]
                 {
                     ArchitectureAssemblies.Domain, ArchitectureAssemblies.Application,
                     ArchitectureAssemblies.Infrastructure, ArchitectureAssemblies.Api
                 })
        {
            foreach (var type in IlScanner.SafeTypes(assembly).Where(t => !IlScanner.IsGenerated(t)))
            {
                if (AllowedRootTypes.Contains(IlScanner.RootType(type).Name)) continue;

                foreach (var method in IlScanner.MethodsOf(type))
                {
                    foreach (var callee in IlScanner.CalledMethods(method))
                    {
                        var reason = Violation(callee);
                        if (reason is not null) violations.Add($"{type.FullName}.{method.Name} -> {reason}");
                    }
                }
            }
        }

        Assert.True(violations.Count == 0, "EF operations that bypass the write guards: " + string.Join("; ", violations.Distinct()));
    }

    // negative control: a scanner that silently finds nothing would make the rule worthless
    private static class Probe
    {
        public static object BadDelete() => Array.Empty<int>().AsQueryable().ExecuteDelete();

        public static object BadRawSql(DbContext context) => context.Database.ExecuteSqlRaw("SELECT 1");

        public static object Good() => Array.Empty<int>().AsQueryable().Count();
    }

    [Fact]
    public void Scanner_DetectsSetBasedWritesAndRawSql()
    {
        var delete = IlScanner.CalledMethods(typeof(Probe).GetMethod(nameof(Probe.BadDelete))!).Select(Violation).ToList();
        var raw = IlScanner.CalledMethods(typeof(Probe).GetMethod(nameof(Probe.BadRawSql))!).Select(Violation).ToList();

        Assert.Contains(delete, v => v is not null && v.EndsWith(".ExecuteDelete", StringComparison.Ordinal));
        Assert.Contains(raw, v => v is not null && v.EndsWith(".ExecuteSqlRaw", StringComparison.Ordinal));
    }

    [Fact]
    public void Scanner_DoesNotFlagOrdinaryQueryCalls() =>
        Assert.DoesNotContain(
            IlScanner.CalledMethods(typeof(Probe).GetMethod(nameof(Probe.Good))!).Select(Violation),
            v => v is not null);
}
