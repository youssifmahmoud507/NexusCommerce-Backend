using System.Reflection;
using System.Reflection.Emit;

namespace NexusCommerce.ArchitectureTests.Rules;

/// <summary>Reads compiled IL to list the methods a method calls. Used by the member-level rules.</summary>
internal static class IlScanner
{
    private const BindingFlags AllDeclared =
        BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
        BindingFlags.Static | BindingFlags.DeclaredOnly;

    private static readonly Dictionary<short, OpCode> Table =
        typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.FieldType == typeof(OpCode))
            .Select(f => (OpCode)f.GetValue(null)!)
            .ToDictionary(o => o.Value);

    public static IEnumerable<Type> SafeTypes(System.Reflection.Assembly assembly)
    {
        try { return assembly.GetTypes(); }
        catch (ReflectionTypeLoadException ex) { return ex.Types.Where(t => t is not null)!; }
    }

    public static bool IsGenerated(Type type)
    {
        for (var t = type; t is not null; t = t.DeclaringType)
        {
            if (t.Name.StartsWith("<>z__", StringComparison.Ordinal)) return true;
            var ns = t.Namespace ?? string.Empty;
            if (ns.StartsWith("System.Runtime.CompilerServices", StringComparison.Ordinal) ||
                ns.StartsWith("Microsoft.CodeAnalysis", StringComparison.Ordinal) ||
                ns.StartsWith("Microsoft.AspNetCore.OpenApi.Generated", StringComparison.Ordinal)) return true;
            if (t.GetCustomAttributesData().Any(a => a.AttributeType.Name == "GeneratedCodeAttribute")) return true;
        }

        return false;
    }

    public static IEnumerable<MethodBase> MethodsOf(Type type) =>
        type.GetMethods(AllDeclared).Cast<MethodBase>().Concat(type.GetConstructors(AllDeclared));

    public static Type RootType(Type type)
    {
        var current = type;
        while (current.DeclaringType is not null) current = current.DeclaringType;
        return current;
    }

    /// <summary>Every method called, constructed or loaded as a function pointer by the method body.</summary>
    public static List<MethodBase> CalledMethods(MethodBase method)
    {
        var result = new List<MethodBase>();

        byte[]? il;
        try { il = method.GetMethodBody()?.GetILAsByteArray(); }
        catch { return result; }
        if (il is null) return result;

        var i = 0;
        while (i < il.Length)
        {
            short code = il[i++];
            if (code == 0xFE && i < il.Length) code = unchecked((short)(0xFE00 | il[i++]));
            if (!Table.TryGetValue(code, out var op)) break;

            var size = op.OperandType switch
            {
                OperandType.InlineNone => 0,
                OperandType.ShortInlineBrTarget or OperandType.ShortInlineI or OperandType.ShortInlineVar => 1,
                OperandType.InlineVar => 2,
                OperandType.InlineI8 or OperandType.InlineR => 8,
                OperandType.InlineSwitch => i + 4 <= il.Length ? 4 + (4 * BitConverter.ToInt32(il, i)) : 0,
                _ => 4
            };

            if ((op == OpCodes.Call || op == OpCodes.Callvirt || op == OpCodes.Newobj || op == OpCodes.Ldftn)
                && i + 4 <= il.Length)
            {
                try
                {
                    var typeArgs = method.DeclaringType is { IsGenericType: true } dt ? dt.GetGenericArguments() : null;
                    var methodArgs = method.IsGenericMethod ? method.GetGenericArguments() : null;
                    var target = method.Module.ResolveMethod(BitConverter.ToInt32(il, i), typeArgs, methodArgs);
                    if (target is not null) result.Add(target);
                }
                catch
                {
                    // an unresolvable token is not a violation
                }
            }

            i += size;
        }

        return result;
    }
}

