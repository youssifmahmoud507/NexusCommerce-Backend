using Microsoft.AspNetCore.Mvc;
using NexusCommerce.Api.Binding;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Errors;

/// <summary>
/// Model-binding errors become the same 400 body as semantic validation. Framework messages are NOT echoed
/// (they can name CLR types): only messages shaped like a code (for example Page.Invalid) are kept;
/// anything else becomes "Invalid". A missing or bad Idempotency-Key sets the top-level code.
/// </summary>
public static class ValidationProblem
{
    public static IActionResult FromModelState(ActionContext context)
    {
        var details = new Dictionary<string, string[]>();

        foreach (var pair in context.ModelState)
        {
            if (pair.Value is null || pair.Value.Errors.Count == 0) continue;

            details[Normalize(pair.Key)] = pair.Value.Errors
                .Select(e => IsCode(e.ErrorMessage) ? e.ErrorMessage : "Invalid")
                .Distinct()
                .ToArray();
        }

        var code = "Common.ValidationFailed";
        var message = "One or more fields are invalid.";

        if (details.TryGetValue(IdempotencyKeyModelBinder.HeaderName, out var keyCodes) &&
            keyCodes.Length > 0 &&
            keyCodes[0].StartsWith("Idempotency.", StringComparison.Ordinal))
        {
            code = keyCodes[0];
            message = code == "Idempotency.KeyRequired"
                ? "The Idempotency-Key header is required."
                : "The Idempotency-Key header is invalid.";
        }

        var error = Error.Validation(code, message, details);
        var problem = NexusProblemDetailsFactory.Create(context.HttpContext, error, StatusCodes.Status400BadRequest);

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" }
        };
    }

    private static string Normalize(string key) =>
        key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;

    private static bool IsCode(string? message)
    {
        if (string.IsNullOrEmpty(message) || message.Length > 64 || !message.Contains('.') ||
            !char.IsUpper(message[0]))
        {
            return false;
        }

        foreach (var c in message)
        {
            if (!char.IsLetterOrDigit(c) && c != '.') return false;
        }

        return true;
    }
}

