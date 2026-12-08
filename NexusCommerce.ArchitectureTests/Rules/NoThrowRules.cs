using System.Reflection;
using System.Reflection.Emit;

namespace NexusCommerce.ArchitectureTests.Rules;

[Trait("Layer", "Architecture")]
[Trait("Module", "Foundation")]
public class NoThrowRules
{
    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
        BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<short, OpCode> OpCodeTable = BuildOpCodeTable();

    // Compiler/generator infrastructure that is not our code.
    private static readonly string[] SkippedNamespacePrefixes =
    [
    "System.Runtime.CompilerServices",
    "Microsoft.CodeAnalysis",
    "Microsoft.AspNetCore.OpenApi.Generated"
];

    // AR-06 (owner rule): no throw statements and no ThrowIf-style helpers in project code.
    [Fact]
    public void ProjectCode_ContainsNoThrowInstructionsOrThrowHelpers()
    {
        var assemblies = new[]
        {
        ArchitectureAssemblies.Domain,
        ArchitectureAssemblies.Application,
        ArchitectureAssemblies.Infrastructure,
        ArchitectureAssemblies.Api
    };

        var violations = new List<string>();

        foreach (var assembly in assemblies)
        {
            foreach (var type in SafeGetTypes(assembly))
            {
                if (IsSkipped(type)) continue;

                var methods = type.GetMethods(AllDeclared).Cast<MethodBase>()
                    .Concat(type.GetConstructors(AllDeclared));

                foreach (var method in methods)
                    Inspect(method, violations);
            }
        }

        Assert.True(violations.Count == 0,
            "throw found in: " + string.Join("; ", violations.Distinct()));
    }

    private static void Inspect(MethodBase method, List<string> violations)
    {
        byte[]? il;
        try { il = method.GetMethodBody()?.GetILAsByteArray(); }
        catch { return; }
        if (il is null) return;

        var i = 0;
        while (i < il.Length)
        {
            short code = il[i++];
            if (code == 0xFE && i < il.Length)
                code = unchecked((short)(0xFE00 | il[i++]));

            if (!OpCodeTable.TryGetValue(code, out var op)) return;

            var operandStart = i;
            var operandSize = OperandSize(op.OperandType, il, i);

            if (op == OpCodes.Throw || op == OpCodes.Rethrow)
            {
                violations.Add($"{method.DeclaringType?.FullName}.{method.Name} (throw)");
            }
            else if ((op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj) &&
                     operandStart + 4 <= il.Length &&
                     IsThrowHelper(method, BitConverter.ToInt32(il, operandStart)))
            {
                violations.Add($"{method.DeclaringType?.FullName}.{method.Name} (Throw helper)");
            }

            i += operandSize;
        }
    }

    private static int OperandSize(OperandType type, byte[] il, int position) => type switch
    {
        OperandType.InlineNone => 0,
        OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
        OperandType.InlineVar => 2,
        OperandType.InlineI8 or OperandType.InlineR => 8,
        OperandType.InlineSwitch => position + 4 <= il.Length ? 4 + (4 * BitConverter.ToInt32(il, position)) : 0,
        _ => 4
    };

    private static bool IsThrowHelper(MethodBase caller, int token)
    {
        try
        {
            var typeArgs = caller.DeclaringType is { IsGenericType: true } dt ? dt.GetGenericArguments() : null;
            var methodArgs = caller.IsGenericMethod ? caller.GetGenericArguments() : null;
            var target = caller.Module.ResolveMethod(token, typeArgs, methodArgs);

            return target is not null &&
                   target.DeclaringType is not null &&
                   typeof(Exception).IsAssignableFrom(target.DeclaringType) &&
                   target.Name.StartsWith("Throw", StringComparison.Ordinal);
        }
        catch
        {
            return false;
        }
    }

    private static bool IsSkipped(Type type)
    {
        // Compiler-synthesized read-only collection used by collection expressions ([]).
        // It is generated code, not project code. Lambda closures (<>c) and async state
        // machines are NOT skipped, because they contain our own code.
        if (type.Name.StartsWith("<>z__", StringComparison.Ordinal)) return true;

        var ns = type.Namespace ?? string.Empty;
        if (SkippedNamespacePrefixes.Any(p => ns.StartsWith(p, StringComparison.Ordinal))) return true;

        return type.GetCustomAttributesData().Any(a => a.AttributeType.Name == "GeneratedCodeAttribute");
    }
    private static IEnumerable<Type> SafeGetTypes(Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t is not null)!; }
    }

    private static Dictionary<short, OpCode> BuildOpCodeTable() =>
        typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null)!)
            .ToDictionary(o => o.Value);
}
