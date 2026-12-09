using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NexusCommerce.Api.Binding;

/// <summary>
/// Put on an action parameter of type PagedRequest. The listed fields are the only ones the endpoint
/// accepts in "sort"; an unknown field is a 400.
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class PagedQueryAttribute : Attribute, IBindingSourceMetadata
{
    public PagedQueryAttribute(params string[] sortFields)
    {
        SortFields = sortFields;
    }

    public string[] SortFields { get; }

    public BindingSource? BindingSource => Microsoft.AspNetCore.Mvc.ModelBinding.BindingSource.Query;
}

