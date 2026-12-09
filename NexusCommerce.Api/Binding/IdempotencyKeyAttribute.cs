using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.Api.Binding;

/// <summary>
/// Put on an action parameter of type IdempotencyKey: it is read from the Idempotency-Key header.
/// MaxLength is per use case (default 100; for example 56 for the order-line cancellation request key).
/// </summary>
[AttributeUsage(AttributeTargets.Parameter)]
public sealed class IdempotencyKeyAttribute : Attribute, IBindingSourceMetadata, IModelNameProvider
{
    public BindingSource? BindingSource => BindingSource.Header;

    public string? Name => IdempotencyKeyModelBinder.HeaderName;

    public int MaxLength { get; set; } = IdempotencyKey.DefaultMaxLength;
}
