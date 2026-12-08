using Microsoft.AspNetCore.Mvc;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Errors;

/// <summary>
/// Model-binding errors become the same Common.ValidationFailed body as semantic validation.
/// Binding messages are NOT echoed (they can name CLR types); each invalid field gets the code "Invalid".
/// </summary>
public static class ValidationProblem
{
    public static IActionResult FromModelState(ActionContext context)
    {
        var details = context.ModelState
            .Where(pair => pair.Value is { Errors.Count: > 0 })
            .ToDictionary(pair => Normalize(pair.Key), pair => new[] { "Invalid" });

        var error = Error.Validation("Common.ValidationFailed", "One or more fields are invalid.", details);
        var problem = NexusProblemDetailsFactory.Create(context.HttpContext, error, StatusCodes.Status400BadRequest);

        return new ObjectResult(problem)
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" }
        };
    }

    private static string Normalize(string key) =>
        key.StartsWith("$.", StringComparison.Ordinal) ? key[2..] : key;
}

