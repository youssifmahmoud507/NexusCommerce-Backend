using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NexusCommerce.Api.Health;

/// <summary>Writes only "Healthy" or "Unhealthy"; check names and descriptions appear in Development only.</summary>
public static class HealthResponseWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report, bool includeDetails)
    {
        var status = report.Status == HealthStatus.Healthy ? "Healthy" : "Unhealthy";

        object body = includeDetails
            ? new
            {
                status,
                checks = report.Entries.Select(e => new
                {
                    name = e.Key,
                    status = e.Value.Status.ToString(),
                    description = e.Value.Description
                })
            }
            : new { status };

        return context.Response.WriteAsJsonAsync(
            body, (System.Text.Json.JsonSerializerOptions?)null, "application/json", context.RequestAborted);
    }
}
