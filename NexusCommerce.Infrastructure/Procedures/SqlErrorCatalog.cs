namespace NexusCommerce.Infrastructure.Procedures;

/// <summary>
/// Collects all module mappings. It never throws. Bad entries are left out and listed in
/// <see cref="Problems"/> so the startup check can stop the host (S-08):
/// a mapping without evidence is rejected, and a number registered with two different
/// codes is removed completely (ambiguous, so it falls back to Common.Unexpected).
/// </summary>
public sealed class SqlErrorCatalog
{
    private readonly Dictionary<int, SqlErrorMapping> _byNumber = [];
    private readonly List<string> _problems = [];

    public SqlErrorCatalog(IEnumerable<ISqlErrorMap> maps)
    {
        var conflicting = new HashSet<int>();

        foreach (var map in maps)
        {
            foreach (var mapping in map.Mappings)
            {
                Add(mapping, conflicting);
            }
        }

        foreach (var number in conflicting)
        {
            _byNumber.Remove(number);
        }
    }

    public IReadOnlyList<string> Problems => _problems;

    public bool IsValid => _problems.Count == 0;

    public bool TryGetMapping(int number, out SqlErrorMapping mapping)
    {
        if (_byNumber.TryGetValue(number, out var found))
        {
            mapping = found;
            return true;
        }

        mapping = null!;
        return false;
    }

    private void Add(SqlErrorMapping mapping, HashSet<int> conflicting)
    {
        if (string.IsNullOrWhiteSpace(mapping.Evidence))
        {
            _problems.Add($"SQL error {mapping.Number} ({mapping.Code}) has no evidence.");
            return;
        }

        if (string.IsNullOrWhiteSpace(mapping.Code) || string.IsNullOrWhiteSpace(mapping.PublicMessage))
        {
            _problems.Add($"SQL error {mapping.Number} needs a code and a public message.");
            return;
        }

        if (conflicting.Contains(mapping.Number))
        {
            return;
        }

        if (_byNumber.TryGetValue(mapping.Number, out var existing))
        {
            if (!string.Equals(existing.Code, mapping.Code, StringComparison.Ordinal))
            {
                _problems.Add($"SQL error {mapping.Number} is mapped to two different codes ({existing.Code} and {mapping.Code}).");
                conflicting.Add(mapping.Number);
            }

            return;
        }

        _byNumber[mapping.Number] = mapping;
    }
}
