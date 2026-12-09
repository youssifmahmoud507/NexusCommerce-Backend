using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusCommerce.Application.Abstractions.Paging;

namespace NexusCommerce.Api.Binding;

/// <summary>Plan E.12: page (default 1), pageSize (default 20, max 100), sort (whitelisted). Problems are codes in model state.</summary>
public sealed class PagedRequestModelBinder : IModelBinder
{
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var query = bindingContext.HttpContext.Request.Query;
        var allowedSortFields = bindingContext.GetParameterAttribute<PagedQueryAttribute>()?.SortFields
                                ?? Array.Empty<string>();

        var failed = false;

        var page = ReadInt(query["page"].ToString(), PagedRequest.DefaultPage, out var pageOk);
        if (!pageOk) { Add(bindingContext, "page", "Page.Invalid"); failed = true; }

        var pageSize = ReadInt(query["pageSize"].ToString(), PagedRequest.DefaultPageSize, out var sizeOk);
        if (!sizeOk) { Add(bindingContext, "pageSize", "PageSize.Invalid"); failed = true; }

        if (!failed)
        {
            var sort = query["sort"].ToString();
            var request = new PagedRequest
            {
                Page = page,
                PageSize = pageSize,
                Sort = sort.Length == 0 ? null : sort
            };

            var validated = request.Validate(allowedSortFields);
            if (validated.TryGetValue(out var ok))
            {
                bindingContext.Result = ModelBindingResult.Success(ok);
                return Task.CompletedTask;
            }

            foreach (var (field, codes) in validated.Error.Details ?? new Dictionary<string, string[]>())
            {
                foreach (var code in codes) Add(bindingContext, field, code);
            }
        }

        bindingContext.Result = ModelBindingResult.Failed();
        return Task.CompletedTask;
    }

    private static int ReadInt(string raw, int fallback, out bool ok)
    {
        if (raw.Length == 0)
        {
            ok = true;
            return fallback;
        }

        ok = int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value);
        return ok ? value : fallback;
    }

    private static void Add(ModelBindingContext context, string key, string code) =>
        context.ModelState.AddModelError(key, code);
}

