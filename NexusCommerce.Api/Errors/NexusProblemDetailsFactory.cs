using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using NexusCommerce.Domain.SharedKernel;

namespace NexusCommerce.Api.Errors;

/// <summary>
/// Builds RFC 9457 bodies: type urn:nexus:error:&lt;code&gt;, safe detail, and extension members
/// code, traceId, correlationId and (for validation only) errors. Never contains SQL or exception text.
/// </summary>
public static class NexusProblemDetailsFactory
{
    public static ProblemDetails Create(HttpContext http, Error error, int status)
    {
        var problem = new ProblemDetails
        {
            Type = $"urn:nexus:error:{error.Code}",
            Title = ReasonPhrases.GetReasonPhrase(status),
            Status = status,
            Detail = error.Message,
            Instance = http.Request.Path.Value
        };

        problem.Extensions["code"] = error.Code;
        problem.Extensions["traceId"] = TraceId(http);
        problem.Extensions["correlationId"] = CorrelationId(http);

        if (error.Type == ErrorType.Validation && error.Details is { Count: > 0 })
        {
            problem.Extensions["errors"] = error.Details;
        }

        return problem;
    }

    public static string TraceId(HttpContext http) => Activity.Current?.Id ?? http.TraceIdentifier;

    public static string CorrelationId(HttpContext http) =>
        http.Items.TryGetValue(ApiContextKeys.CorrelationIdItem, out var value) && value is string text && text.Length > 0
            ? text
            : TraceId(http);

    /// <summary>Renders bare framework status codes (401/403/404...) as ProblemDetails (UseStatusCodePages).</summary>
    public static async Task WriteForStatusCodeAsync(StatusCodeContext context)
    {
        var http = context.HttpContext;
        var status = http.Response.StatusCode;

        var error = status switch
        {
            StatusCodes.Status401Unauthorized => Error.Unauthorized("Common.Unauthorized", "Authentication is required."),
            StatusCodes.Status403Forbidden => Error.Forbidden("Common.Forbidden", "You do not have access to this resource."),
            StatusCodes.Status404NotFound => Error.NotFound("Common.NotFound", "The resource was not found."),
            _ => Error.Unexpected("Common.Unexpected", "The request could not be completed.")
        };

        http.Response.ContentType = "application/problem+json";
        await http.Response.WriteAsJsonAsync(
            Create(http, error, status), (System.Text.Json.JsonSerializerOptions?)null, "application/problem+json");
    }
}

