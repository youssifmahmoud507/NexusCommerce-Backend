using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Application.Abstractions.Paging;

/// <summary>
/// Raw paging input. Call <see cref="Validate"/> to get a normalized request.
/// Sort format: comma list of field:asc|desc (direction optional, default asc), whitelisted per endpoint.
/// </summary>
public sealed record PagedRequest
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxSortFields = 5;

    public int Page { get; init; } = DefaultPage;

    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Raw value, e.g. "price:desc,name".</summary>
    public string? Sort { get; init; }

    /// <summary>Filled by <see cref="Validate"/>.</summary>
    public IReadOnlyList<SortSpec> SortSpecs { get; init; } = [];

    public int Skip => (int)Math.Min(((long)Page - 1) * PageSize, int.MaxValue);

    public Result<PagedRequest> Validate(IReadOnlyCollection<string> allowedSortFields)
    {
        var details = new Dictionary<string, List<string>>();

        if (Page < 1)
            Add(details, "page", "Page.Invalid");
        else if (PageSize >= 1 && PageSize <= MaxPageSize && ((long)Page - 1) * PageSize > int.MaxValue)
            Add(details, "page", "Page.TooLarge");

        if (PageSize < 1 || PageSize > MaxPageSize)
            Add(details, "pageSize", "PageSize.Invalid");

        var specs = ParseSort(Sort, allowedSortFields, details);

        if (details.Count > 0)
        {
            var dictionary = details.ToDictionary(
                pair => pair.Key,
                pair => pair.Value.ToArray());

            return Result.Failure<PagedRequest>(Error.Validation(
                "Common.ValidationFailed",
                "The paging parameters are invalid.",
                dictionary));
        }

        return Result.Success(this with { SortSpecs = specs });
    }

    private static List<SortSpec> ParseSort(
        string? raw,
        IReadOnlyCollection<string> allowed,
        Dictionary<string, List<string>> details)
    {
        var specs = new List<SortSpec>();
        if (string.IsNullOrWhiteSpace(raw)) return specs;

        var segments = raw.Split(',');
        if (segments.Length > MaxSortFields)
        {
            Add(details, "sort", "Sort.TooManyFields");
            return specs;
        }

        foreach (var segment in segments)
        {
            var parts = segment.Split(':');
            var field = parts[0].Trim();
            var descending = false;

            if (field.Length == 0 || parts.Length > 2)
            {
                Add(details, "sort", "Sort.Invalid");
                continue;
            }

            if (parts.Length == 2)
            {
                var direction = parts[1].Trim();
                if (direction.Equals("desc", StringComparison.OrdinalIgnoreCase)) descending = true;
                else if (!direction.Equals("asc", StringComparison.OrdinalIgnoreCase))
                {
                    Add(details, "sort", "Sort.InvalidDirection");
                    continue;
                }
            }

            var canonical = allowed.FirstOrDefault(a => a.Equals(field, StringComparison.OrdinalIgnoreCase));
            if (canonical is null)
            {
                Add(details, "sort", "Sort.UnknownField");
                continue;
            }

            if (specs.Any(s => s.Field.Equals(canonical, StringComparison.Ordinal)))
            {
                Add(details, "sort", "Sort.DuplicateField");
                continue;
            }

            specs.Add(new SortSpec(canonical, descending));
        }

        return specs;
    }

    private static void Add(Dictionary<string, List<string>> details, string key, string code)
    {
        if (!details.TryGetValue(key, out var list))
        {
            list = [];
            details[key] = list;
        }

        if (!list.Contains(code)) list.Add(code);
    }
}
