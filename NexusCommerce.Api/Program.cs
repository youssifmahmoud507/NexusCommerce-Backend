using NexusCommerce.Api.Configuration;
using NexusCommerce.Api.DependencyInjection;
using NexusCommerce.Api.Errors;
using NexusCommerce.Api.Health;
using NexusCommerce.Api.Middleware;
using NexusCommerce.Api.OpenApi;
using NexusCommerce.Infrastructure.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = 1_048_576; // 1 MB
});

builder.Logging.ClearProviders();
if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddSimpleConsole(options => options.IncludeScopes = true);
}
else
{
    builder.Logging.AddJsonConsole(options => options.IncludeScopes = true);
}

builder.Services.AddNexusInfrastructure(builder.Configuration);
builder.Services.AddNexusApi();
builder.Services.AddNexusOpenApi();

var app = builder.Build();

// Middleware order is fixed by plan E.5.
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseExceptionHandler(_ => { });
app.UseStatusCodePages(NexusProblemDetailsFactory.WriteForStatusCodeAsync);

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseRouting();
app.UseCors(CorsOptions.PolicyName);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapNexusHealthChecks();
app.MapNexusOpenApi();

app.Run();

/// <summary>Public so that WebApplicationFactory&lt;Program&gt; can start the application in tests.</summary>
public partial class Program
{
}
