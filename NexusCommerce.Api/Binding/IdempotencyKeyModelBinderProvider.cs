using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.Api.Binding;

public sealed class IdempotencyKeyModelBinderProvider : IModelBinderProvider
{
    public IModelBinder? GetBinder(ModelBinderProviderContext context) =>
        context.Metadata.ModelType == typeof(IdempotencyKey) ? new IdempotencyKeyModelBinder() : null;
}

