namespace NexusCommerce.Api.OpenApi;


/// <summary>Swagger UI over the first-party document, served outside Production only (path /swagger).</summary>
public static class SwaggerUiConfiguration
{
    public static WebApplication UseNexusSwaggerUi(this WebApplication app)
    {
        if (!app.Environment.IsProduction())
        {
            app.UseSwaggerUI(options =>
            {
                options.SwaggerEndpoint("/openapi/v1.json", "Nexus Commerce v1");
                options.DocumentTitle = "Nexus Commerce API";
            });
        }

        return app;
    }
}
