using System.Globalization;
using NexusCommerce.Api.Configuration;
using NexusCommerce.Api.DependencyInjection;
using NexusCommerce.Api.Errors;
using NexusCommerce.Api.Health;
using NexusCommerce.Api.Middleware;
using NexusCommerce.Api.OpenApi;
using NexusCommerce.Application.DependencyInjection;
using NexusCommerce.Infrastructure.DependencyInjection;

const long DefaultMaxRequestBodyBytes = 1_048_576; // 1 MB

var builder = WebApplication.CreateBuilder(args);

// Api:MaxRequestBodySizeBytes is optional; anything missing, not numeric or not positive uses the 1 MB default.
var maxRequestBodyBytes =
    long.TryParse(builder.Configuration["Api:MaxRequestBodySizeBytes"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var configuredLimit)
    && configuredLimit > 0
        ? configuredLimit
        : DefaultMaxRequestBodyBytes;

builder.WebHost.ConfigureKestrel(options =>
{
    options.AddServerHeader = false;
    options.Limits.MaxRequestBodySize = maxRequestBodyBytes;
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
builder.Services.AddNexusApplication();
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
app.UseCors(NexusCommerce.Api.Configuration.CorsOptions.PolicyName);
app.UseAuthentication();
// SEC-M01-002: the limiter must see the authenticated user for the "authenticated" per-user policy.
// It stays BEFORE authorization so that unauthenticated floods against protected endpoints are still throttled.
app.UseRateLimiter();
app.UseAuthorization();
app.UseMiddleware<UserScopeMiddleware>();

app.UseNexusSwaggerUi();   // F-01: Swagger UI outside Production, before the endpoints
app.MapControllers();
app.MapNexusHealthChecks();
app.MapNexusOpenApi();

app.Run();

/// <summary>Public so that WebApplicationFactory&lt;Program&gt; can start the application in tests.</summary>
public partial class Program
{
}
