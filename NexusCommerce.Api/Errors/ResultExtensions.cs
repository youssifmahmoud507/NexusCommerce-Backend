using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Errors;

/// <summary>Turns a Result into an HTTP result using the single status mapping of plan E.2.</summary>
public static class ResultExtensions
{
    public static int StatusCodeFor(ErrorType type) => type switch
    {
        ErrorType.Validation => StatusCodes.Status400BadRequest,
        ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ErrorType.NotFound => StatusCodes.Status404NotFound,
        ErrorType.Conflict => StatusCodes.Status409Conflict,
        ErrorType.BusinessRule => StatusCodes.Status422UnprocessableEntity,
        ErrorType.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError
    };

    /// <summary>Success is 204 No Content.</summary>
    public static IActionResult ToActionResult(this Result result, ControllerBase controller) =>
        result.IsSuccess ? controller.NoContent() : ProblemFor(result.Error, controller.HttpContext);

    /// <summary>Success is 200 with the value, or whatever <paramref name="onSuccess"/> returns (for example 201 + Location).</summary>
    public static ActionResult<T> ToActionResult<T>(
        this Result<T> result,
        ControllerBase controller,
        Func<T, ActionResult>? onSuccess = null)
    {
        if (!result.TryGetValue(out var value))
        {
            return ProblemFor(result.Error, controller.HttpContext);
        }

        if (value is IReplayAware { IsReplayed: true })
        {
            controller.Response.Headers[ApiContextKeys.IdempotentReplayedHeader] = "true";
        }

        return onSuccess is null ? controller.Ok(value) : onSuccess(value);
    }

    /// <summary>Success factory for creation: 201 with a Location header.</summary>
    public static Func<T, ActionResult> CreatedAt<T>(this ControllerBase controller, string location) =>
        value => controller.Created(location, value);

    public static ActionResult ProblemFor(Error error, HttpContext http)
    {
        if (error.Code == ApiContextKeys.CancelledCode)
        {
            return new StatusCodeResult(499);
        }

        var status = StatusCodeFor(error.Type);

        if (status == StatusCodes.Status503ServiceUnavailable &&
            error.Code is "Database.DeadlockExhausted" or "Database.DeadlockVictim")
        {
            http.Response.Headers[HeaderNames.RetryAfter] = "1";
        }

        return new ObjectResult(NexusProblemDetailsFactory.Create(http, error, status))
        {
            StatusCode = status,
            ContentTypes = { "application/problem+json" }
        };
    }
}

