using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using NexusCommerce.Application.Abstractions.Procedures;

namespace NexusCommerce.Api.OpenApi;

/// <summary>
/// First-party OpenAPI (plan E.11). Transformers add API info, the standard problem responses,
/// and a proper string "Idempotency-Key" header for actions that take an IdempotencyKey.
/// The bearer scheme is added only after A-01 is approved (Module 2).
/// The document is served outside Production only.
/// </summary>
public static class OpenApiConfiguration
{
    private const string ProblemContentType = "application/problem+json";

    public static IServiceCollection AddNexusOpenApi(this IServiceCollection services)
    {
        services.AddOpenApi("v1", options =>
        {
            options.AddDocumentTransformer((document, context, cancellationToken) =>
            {
                document.Info = new OpenApiInfo
                {
                    Title = "Nexus Commerce API",
                    Version = "v1",
                    Description = "Multi-vendor marketplace backend. Errors use RFC 9457 problem details with a stable code."
                };
                return Task.CompletedTask;
            });

            options.AddOperationTransformer((operation, context, cancellationToken) =>
            {
                operation.Responses ??= new OpenApiResponses();

                AddProblem(operation, "500", "An unexpected error occurred.");
                AddProblem(operation, "503", "The service is temporarily unavailable.");

                if (context.Description.ParameterDescriptions.Count > 0)
                {
                    AddProblem(operation, "400", "The request is invalid (Common.ValidationFailed).");
                }

                var requiresAuthorization = context.Description.ActionDescriptor.EndpointMetadata
                    .OfType<IAuthorizeData>().Any();
                if (requiresAuthorization)
                {
                    AddProblem(operation, "401", "Authentication is required.");
                    AddProblem(operation, "403", "The caller is not allowed to do this.");
                }

                AddIdempotencyKeyHeader(operation, context);
                return Task.CompletedTask;
            });
        });

        return services;
    }

    /// <summary>Maps /openapi/v1.json outside Production.</summary>
    public static WebApplication MapNexusOpenApi(this WebApplication app)
    {
        if (!app.Environment.IsProduction())
        {
            app.MapOpenApi().AllowAnonymous();
        }

        return app;
    }

    private static void AddProblem(OpenApiOperation operation, string statusCode, string description)
    {
        if (operation.Responses!.ContainsKey(statusCode)) return;

        operation.Responses.Add(statusCode, new OpenApiResponse
        {
            Description = description,
            Content = new Dictionary<string, OpenApiMediaType> { [ProblemContentType] = new OpenApiMediaType() }
        });
    }

    private static void AddIdempotencyKeyHeader(OpenApiOperation operation, OpenApiOperationTransformerContext context)
    {
        var parameter = context.Description.ParameterDescriptions
            .FirstOrDefault(p => p.Type == typeof(IdempotencyKey));
        if (parameter is null) return;

        operation.Parameters ??= [];
        foreach (var existing in operation.Parameters.Where(p => p.Name == parameter.Name).ToList())
        {
            operation.Parameters.Remove(existing);
        }

        operation.Parameters.Add(new OpenApiParameter
        {
            Name = parameter.Name,
            In = ParameterLocation.Header,
            Required = true,
            Description = "Unique key (16-100 characters: letters, digits, '.', '_', ':', '-') that makes the request safe to retry.",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
        });
    }
}
