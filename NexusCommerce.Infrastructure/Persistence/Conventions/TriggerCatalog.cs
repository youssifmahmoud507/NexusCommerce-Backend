namespace NexusCommerce.Infrastructure.Persistence.Conventions;

/// <summary>
/// The 40 triggers of sql/20_triggers_integrity.sql and sql/21_triggers_lifecycle.sql.
/// EF must not use the OUTPUT clause on these tables (plan D.3 item 11).
/// Entries are GENERATED: run tools/Generate-TriggerCatalog.ps1 and paste its output between the markers.
/// Integration test DB-10 compares this list with sys.triggers.
/// </summary>
public static class TriggerCatalog
{
    // BEGIN GENERATED
    private static readonly TriggerEntry[] AllEntries =
    {
        // paste the generated lines here, e.g.:  new("SomeTable", "TR_SomeTable_Guard"),
    };
    // END GENERATED

    private static readonly Dictionary<string, IReadOnlyList<string>> ByTable = AllEntries.GroupBy(e => e.Table, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(e => e.Trigger).ToArray(), StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<TriggerEntry> Entries => AllEntries;

    public static bool ContainsTable(string table) => ByTable.ContainsKey(table);

    /// <summary>Trigger names on a table (empty when none).</summary>
    public static IReadOnlyList<string> For(string table) => ByTable.TryGetValue(table, out var triggers) ? triggers : Array.Empty<string>();
}

