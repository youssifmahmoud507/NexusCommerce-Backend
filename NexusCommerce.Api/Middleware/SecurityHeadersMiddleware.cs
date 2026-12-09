namespace NexusCommerce.Api.Middleware;

/// <summary>
/// Plan E.10. Adds the baseline security headers to every response, including errors, by setting them
/// when the response starts. Removes the Server header. The documentation UI path keeps the default CSP off.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    public const string DocumentationPathPrefix = "/swagger";

    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public Task InvokeAsync(HttpContext context)
    {
        var isDocumentation = context.Request.Path.StartsWithSegments(DocumentationPathPrefix);

        context.Response.OnStarting(static state =>
        {
            var (http, docs) = ((HttpContext, bool))state;
            Apply(http.Response, docs);
            return Task.CompletedTask;
        }, (context, isDocumentation));

        return _next(context);
    }

    public static void Apply(HttpResponse response, bool isDocumentation)
    {
        var headers = response.Headers;

        headers["X-Content-Type-Options"] = "nosniff";
        headers["X-Frame-Options"] = "DENY";
        headers["Referrer-Policy"] = "no-referrer";
        headers["Permissions-Policy"] = "geolocation=(), microphone=(), camera=()";

        if (!headers.ContainsKey("Cache-Control"))
        {
            headers["Cache-Control"] = "no-store";
        }

        if (!isDocumentation)
        {
            headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
        }

        headers.Remove("Server");
    }
}

