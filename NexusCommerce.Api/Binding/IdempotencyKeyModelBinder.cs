using Microsoft.AspNetCore.Mvc.ModelBinding;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.Api.Binding;

/// <summary>
/// Reads the Idempotency-Key header. A missing or invalid key becomes a model-state error whose
/// message is the code (Idempotency.KeyRequired / Idempotency.KeyInvalid); ValidationProblem turns it into a 400.
/// </summary>
public sealed class IdempotencyKeyModelBinder : IModelBinder
{
    public const string HeaderName = "Idempotency-Key";

    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        var raw = bindingContext.HttpContext.Request.Headers[HeaderName].ToString();
        var maxLength = bindingContext.GetParameterAttribute<IdempotencyKeyAttribute>()?.MaxLength
                        ?? IdempotencyKey.DefaultMaxLength;

        var parsed = IdempotencyKey.Parse(string.IsNullOrEmpty(raw) ? null : raw, maxLength);

        if (parsed.TryGetValue(out var key))
        {
            bindingContext.Result = ModelBindingResult.Success(key);
        }
        else
        {
            bindingContext.ModelState.AddModelError(HeaderName, parsed.Error.Code);
            bindingContext.Result = ModelBindingResult.Failed();
        }

        return Task.CompletedTask;
    }
}

