using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusCommerce.Application.Abstractions.Paging;

namespace NexusCommerce.Api.Binding;

public sealed class PagedRequestModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(PagedRequest) ? new PagedRequestModelBinder() : null;
}

